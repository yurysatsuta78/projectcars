using Auctions.Application.Abstractions;
using Auctions.Domain.Entities;
using Auctions.Domain.Enums;
using Auctions.Domain.Repositories;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Auctions.Infrastructure.BackgroundJobs;

public sealed class AuctionLifecycleWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<AuctionLifecycleWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("AuctionLifecycleWorker started.");

        using var timer = new PeriodicTimer(PollInterval);
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await RunIterationAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred in AuctionLifecycleWorker iteration.");
            }
        }
    }

    public async Task RunIterationAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var lotRepo = scope.ServiceProvider.GetRequiredService<IAuctionLotRepository>();
        var depositRepo = scope.ServiceProvider.GetRequiredService<IBidderLotDepositRepository>();
        var distributedLock = scope.ServiceProvider.GetRequiredService<IDistributedLockService>();
        var eventPublisher = scope.ServiceProvider.GetRequiredService<IAuctionEventPublisher>();
        var realtimeNotifier = scope.ServiceProvider.GetRequiredService<IAuctionRealtimeNotifier>();
        var fileStorage = scope.ServiceProvider.GetRequiredService<IFileStorageService>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var nowUtc = DateTime.UtcNow;

        // 1. Start scheduled lots
        var scheduledLots = await lotRepo.GetScheduledToStartAsync(nowUtc, cancellationToken);
        foreach (var lot in scheduledLots)
        {
            if (lot.StartScheduled(nowUtc).IsSuccess)
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                await realtimeNotifier.NotifyLotStatusChangedAsync(
                    new LotStatusChangedNotification(
                        lot.Id, lot.Status.ToString(), lot.CurrentPrice, lot.BidCount, lot.CurrentWinnerId, lot.EndsAtUtc, nowUtc),
                    cancellationToken);
            }
        }

        // 2. Close expired active lots
        var expiredActive = await lotRepo.GetExpiredActiveAsync(nowUtc, cancellationToken);
        foreach (var lot in expiredActive)
        {
            await using var lockHandle = await distributedLock.AcquireAsync(
                $"lock:auction:{lot.Id}",
                TimeSpan.FromSeconds(10),
                TimeSpan.FromSeconds(2),
                cancellationToken);

            if (lockHandle is null)
            {
                continue;
            }

            // Re-check EndsAtUtc in case anti-sniping extended it before lock was acquired
            if (lot.Status != AuctionStatus.Active || lot.EndsAtUtc > DateTime.UtcNow)
            {
                continue;
            }

            var closeResult = lot.CloseExpired(nowUtc);
            if (closeResult.IsFailure)
            {
                continue;
            }

            var allBidders = await lotRepo.GetDistinctAcceptedBidderIdsAsync(lot.Id, cancellationToken);
            var losers = lot.CurrentWinnerId.HasValue
                ? allBidders.Where(id => id != lot.CurrentWinnerId.Value).ToList()
                : allBidders.ToList();

            var releaseSeller = closeResult.Value == AuctionStatus.NoBids;
            var outcome = closeResult.Value switch
            {
                AuctionStatus.NoBids => AuctionOutcome.NoBids,
                AuctionStatus.ReserveNotMet => AuctionOutcome.ReserveNotMet,
                _ => AuctionOutcome.PendingConfirmation
            };

            if (releaseSeller)
            {
                await depositRepo.DeactivateByLotAsync(lot.Id, cancellationToken);
            }

            await eventPublisher.PublishAsync(
                new AuctionEndedEvent(
                    lot.Id,
                    outcome,
                    lot.SellerId,
                    lot.CurrentWinnerId,
                    losers,
                    releaseSeller,
                    nowUtc),
                cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            await realtimeNotifier.NotifyLotStatusChangedAsync(
                new LotStatusChangedNotification(
                    lot.Id, lot.Status.ToString(), lot.CurrentPrice, lot.BidCount, lot.CurrentWinnerId, lot.EndsAtUtc, nowUtc),
                cancellationToken);
        }

        // 3. Expire 24h ReserveNotMet decisions
        var expiredReserve = await lotRepo.GetExpiredReserveDecisionsAsync(nowUtc, cancellationToken);
        foreach (var lot in expiredReserve)
        {
            if (lot.ExpireReserveDecision(nowUtc).IsFailure)
            {
                continue;
            }

            await depositRepo.DeactivateByLotAsync(lot.Id, cancellationToken);

            await eventPublisher.PublishAsync(
                new ReleaseDepositRequestedEvent(
                    lot.Id, lot.SellerId, DepositRole.Seller,
                    "Истёк срок решения по резервной цене (24ч)",
                    $"reserve-expire-seller:{lot.Id}", nowUtc),
                cancellationToken);

            if (lot.CurrentWinnerId.HasValue)
            {
                await eventPublisher.PublishAsync(
                    new ReleaseDepositRequestedEvent(
                        lot.Id, lot.CurrentWinnerId.Value, DepositRole.Buyer,
                        "Истёк срок решения продавца по резервной цене (24ч)",
                        $"reserve-expire-buyer:{lot.Id}:{lot.CurrentWinnerId.Value}", nowUtc),
                    cancellationToken);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);

            await realtimeNotifier.NotifyLotStatusChangedAsync(
                new LotStatusChangedNotification(
                    lot.Id, lot.Status.ToString(), lot.CurrentPrice, lot.BidCount, lot.CurrentWinnerId, lot.EndsAtUtc, nowUtc),
                cancellationToken);
        }

        // 4. Auto-complete 7-day PendingConfirmation lots with no open disputes
        var expiredConfirmations = await lotRepo.GetExpiredConfirmationsAsync(nowUtc, cancellationToken);
        foreach (var lot in expiredConfirmations)
        {
            if (lot.Disputes.Any(d => d.Status == DisputeStatus.Open))
            {
                continue;
            }

            if (lot.AutoCompleteExpiredConfirmation(nowUtc).IsFailure)
            {
                continue;
            }

            await depositRepo.DeactivateByLotAsync(lot.Id, cancellationToken);

            await eventPublisher.PublishAsync(
                new ReleaseDepositRequestedEvent(
                    lot.Id, lot.SellerId, DepositRole.Seller,
                    "Автоматическое завершение сделки по истечении 7 дней без споров",
                    $"auto-complete-seller:{lot.Id}", nowUtc),
                cancellationToken);

            if (lot.CurrentWinnerId.HasValue)
            {
                await eventPublisher.PublishAsync(
                    new ReleaseDepositRequestedEvent(
                        lot.Id, lot.CurrentWinnerId.Value, DepositRole.Buyer,
                        "Автоматическое завершение сделки по истечении 7 дней без споров",
                        $"auto-complete-buyer:{lot.Id}:{lot.CurrentWinnerId.Value}", nowUtc),
                    cancellationToken);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);

            await realtimeNotifier.NotifyLotStatusChangedAsync(
                new LotStatusChangedNotification(
                    lot.Id, lot.Status.ToString(), lot.CurrentPrice, lot.BidCount, lot.CurrentWinnerId, lot.EndsAtUtc, nowUtc),
                cancellationToken);
        }

        // 5. Delete private VIN plate photos 24h after moderation (preserving Vin & IsVinVerified)
        var vinCutoff = nowUtc.Subtract(AuctionLot.VinPlateRetentionWindow);
        var expiredVinLots = await lotRepo.GetLotsWithExpiredVinPlatesAsync(vinCutoff, cancellationToken);
        foreach (var lot in expiredVinLots)
        {
            var imageKey = lot.VinPlateImageUrl;
            if (!string.IsNullOrWhiteSpace(imageKey))
            {
                try
                {
                    await fileStorage.DeleteAsync(imageKey, cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to delete expired VIN plate photo {Key} for lot {LotId}", imageKey, lot.Id);
                }
            }

            lot.ClearVinPlateImage(nowUtc);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
