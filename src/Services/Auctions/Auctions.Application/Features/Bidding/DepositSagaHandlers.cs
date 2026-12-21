using Auctions.Application.Abstractions;
using Auctions.Domain.Entities;
using Auctions.Domain.Enums;
using Auctions.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;

namespace Auctions.Application.Features.Bidding;

public sealed record HandleDepositFrozenCommand(
    Guid LotId,
    Guid? BidId,
    Guid UserId,
    DepositRole Role,
    decimal Amount,
    Guid HoldId,
    DateTime FrozenAtUtc) : ICommand;

public sealed class HandleDepositFrozenCommandHandler(
    IAuctionLotRepository lotRepository,
    IBidderLotDepositRepository depositRepository,
    IAuctionReferenceRepository referenceRepository,
    IDistributedLockService distributedLock,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<HandleDepositFrozenCommand>
{
    public async Task<Result> Handle(HandleDepositFrozenCommand request, CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        if (request.Role == DepositRole.Seller)
        {
            var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken);
            if (lot is null || lot.Status != AuctionStatus.PendingSellerDeposit)
            {
                return Result.Success();
            }

            lot.MarkSellerDepositFrozen(nowUtc);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await realtimeNotifier.NotifyLotStatusChangedAsync(
                new LotStatusChangedNotification(
                    lot.Id,
                    lot.Status.ToString(),
                    lot.CurrentPrice,
                    lot.BidCount,
                    lot.CurrentWinnerId,
                    lot.EndsAtUtc,
                    nowUtc),
                cancellationToken);

            return Result.Success();
        }

        // Buyer deposit frozen -> serialize bid application with Redis Lock
        await using var lockHandle = await distributedLock.AcquireAsync(
            $"lock:auction:{request.LotId}",
            expiry: TimeSpan.FromSeconds(10),
            waitTime: TimeSpan.FromSeconds(5),
            cancellationToken: cancellationToken);

        if (lockHandle is null)
        {
            throw new InvalidOperationException($"Could not acquire lock for lot {request.LotId} during DepositFrozen handling.");
        }

        var existingDeposit = await depositRepository.GetByLotAndUserAsync(request.LotId, request.UserId, cancellationToken);
        if (existingDeposit is null)
        {
            await depositRepository.AddAsync(
                new BidderLotDeposit(request.LotId, request.UserId, request.HoldId, request.Amount, request.FrozenAtUtc),
                cancellationToken);
        }

        if (!request.BidId.HasValue)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }

        var activeLot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken);
        var pendingBid = await lotRepository.GetBidByIdAsync(request.BidId.Value, cancellationToken);
        if (activeLot is null || pendingBid is null || pendingBid.Status != BidStatus.PendingDeposit)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }

        var (accepted, antiSniping, rejectionReason) = activeLot.ApplyPendingBidAfterDepositFrozen(pendingBid, nowUtc);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (accepted)
        {
            var bidder = await referenceRepository.GetUserAsync(request.UserId, cancellationToken);
            await realtimeNotifier.NotifyBidPlacedAsync(
                new BidPlacedNotification(
                    activeLot.Id,
                    pendingBid.Id,
                    pendingBid.BidderId,
                    bidder?.ShortDisplayName ?? "Участник",
                    pendingBid.Amount,
                    activeLot.CurrentPrice,
                    activeLot.BidCount,
                    activeLot.IsReserveMet,
                    activeLot.EndsAtUtc,
                    antiSniping,
                    pendingBid.CreatedAtUtc),
                cancellationToken);
        }
        else
        {
            // Deposit remains active on this lot so the user's next bid executes immediately!
            await realtimeNotifier.NotifyBidRejectedAsync(
                request.UserId,
                new BidRejectedNotification(
                    activeLot.Id,
                    pendingBid.Id,
                    pendingBid.Amount,
                    "Auctions.OutbidDuringDepositFreeze",
                    rejectionReason ?? "Ставка была перебита во время заморозки задатка.",
                    DepositKeptActive: true,
                    nowUtc),
                cancellationToken);
        }

        return Result.Success();
    }
}

public sealed record HandleDepositFreezeFailedCommand(
    Guid LotId,
    Guid? BidId,
    Guid UserId,
    DepositRole Role,
    decimal Amount,
    string ReasonCode,
    string Reason) : ICommand;

public sealed class HandleDepositFreezeFailedCommandHandler(
    IAuctionLotRepository lotRepository,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<HandleDepositFreezeFailedCommand>
{
    public async Task<Result> Handle(HandleDepositFreezeFailedCommand request, CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        if (request.Role == DepositRole.Seller)
        {
            var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken);
            if (lot is null || lot.Status != AuctionStatus.PendingSellerDeposit)
            {
                return Result.Success();
            }

            lot.MarkSellerDepositFailed(request.Reason, nowUtc);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await realtimeNotifier.NotifyBidRejectedAsync(
                request.UserId,
                new BidRejectedNotification(
                    lot.Id,
                    null,
                    request.Amount,
                    request.ReasonCode,
                    $"Не удалось заморозить задаток продавца ($50): {request.Reason}",
                    DepositKeptActive: false,
                    nowUtc),
                cancellationToken);

            return Result.Success();
        }

        if (request.BidId.HasValue)
        {
            var bid = await lotRepository.GetBidByIdAsync(request.BidId.Value, cancellationToken);
            if (bid is not null && bid.Status == BidStatus.PendingDeposit)
            {
                bid.MarkRejected(request.Reason);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        await realtimeNotifier.NotifyBidRejectedAsync(
            request.UserId,
            new BidRejectedNotification(
                request.LotId,
                request.BidId,
                request.Amount,
                request.ReasonCode,
                request.Reason,
                DepositKeptActive: false,
                nowUtc),
            cancellationToken);

        return Result.Success();
    }
}
