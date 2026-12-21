using Auctions.Application.Abstractions;
using Auctions.Domain.Errors;
using Auctions.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;

namespace Auctions.Application.Features.PostAuction;

public sealed record AcceptHighestBidCommand(Guid LotId, Guid SellerId) : ICommand;

public sealed class AcceptHighestBidCommandHandler(
    IAuctionLotRepository lotRepository,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<AcceptHighestBidCommand>
{
    public async Task<Result> Handle(AcceptHighestBidCommand request, CancellationToken cancellationToken)
    {
        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        var nowUtc = DateTime.UtcNow;
        var result = lot.AcceptHighestBidUnderReserve(request.SellerId, nowUtc);
        if (result.IsFailure)
        {
            return result;
        }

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
}

public sealed record RejectHighestBidCommand(Guid LotId, Guid SellerId) : ICommand;

public sealed class RejectHighestBidCommandHandler(
    IAuctionLotRepository lotRepository,
    IBidderLotDepositRepository depositRepository,
    IAuctionEventPublisher eventPublisher,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<RejectHighestBidCommand>
{
    public async Task<Result> Handle(RejectHighestBidCommand request, CancellationToken cancellationToken)
    {
        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        var nowUtc = DateTime.UtcNow;
        var result = lot.RejectHighestBidUnderReserve(request.SellerId, nowUtc);
        if (result.IsFailure)
        {
            return result;
        }

        await depositRepository.DeactivateByLotAsync(lot.Id, cancellationToken);

        await eventPublisher.PublishAsync(
            new ReleaseDepositRequestedEvent(
                lot.Id,
                lot.SellerId,
                DepositRole.Seller,
                "Продавец отказался от продажи ниже резервной цены",
                $"reserve-reject-seller:{lot.Id}",
                nowUtc),
            cancellationToken);

        if (lot.CurrentWinnerId.HasValue)
        {
            await eventPublisher.PublishAsync(
                new ReleaseDepositRequestedEvent(
                    lot.Id,
                    lot.CurrentWinnerId.Value,
                    DepositRole.Buyer,
                    "Продавец отказался от продажи ниже резервной цены",
                    $"reserve-reject-buyer:{lot.Id}:{lot.CurrentWinnerId.Value}",
                    nowUtc),
                cancellationToken);
        }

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
}
