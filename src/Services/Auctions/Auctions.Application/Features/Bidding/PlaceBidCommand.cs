using Auctions.Application.Abstractions;
using Auctions.Application.DTOs;
using Auctions.Domain.Entities;
using Auctions.Domain.Enums;
using Auctions.Domain.Errors;
using Auctions.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using FluentValidation;

namespace Auctions.Application.Features.Bidding;

public sealed record PlaceBidCommand(
    Guid LotId,
    Guid BidderId,
    decimal Amount) : ICommand<PlaceBidResponseDto>;

public sealed class PlaceBidCommandValidator : AbstractValidator<PlaceBidCommand>
{
    public PlaceBidCommandValidator()
    {
        RuleFor(x => x.LotId).NotEmpty();
        RuleFor(x => x.BidderId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0m);
    }
}

public sealed class PlaceBidCommandHandler(
    IAuctionLotRepository lotRepository,
    IBidderLotDepositRepository depositRepository,
    IAuctionReferenceRepository referenceRepository,
    IDistributedLockService distributedLock,
    IAuctionEventPublisher eventPublisher,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<PlaceBidCommand, PlaceBidResponseDto>
{
    public async Task<Result<PlaceBidResponseDto>> Handle(PlaceBidCommand request, CancellationToken cancellationToken)
    {
        await using var lockHandle = await distributedLock.AcquireAsync(
            $"lock:auction:{request.LotId}",
            expiry: TimeSpan.FromSeconds(10),
            waitTime: TimeSpan.FromSeconds(5),
            cancellationToken: cancellationToken);

        if (lockHandle is null)
        {
            return AuctionErrors.LockUnavailable();
        }

        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        var nowUtc = DateTime.UtcNow;
        var bidder = await referenceRepository.GetUserAsync(request.BidderId, cancellationToken);
        if (bidder is null)
        {
            bidder = new UserReplica(request.BidderId, "Участник", string.Empty, string.Empty);
            await referenceRepository.UpsertUserAsync(bidder, cancellationToken);
        }
        var hasDeposit = await depositRepository.HasActiveDepositAsync(lot.Id, request.BidderId, cancellationToken);

        if (hasDeposit)
        {
            var placeResult = lot.PlaceAcceptedBid(
                request.BidderId,
                request.Amount,
                nowUtc,
                bidder?.AuctionBannedUntilUtc);

            if (placeResult.IsFailure)
            {
                return placeResult.Error;
            }

            var (bid, antiSniping) = placeResult.Value;
            await lotRepository.AddBidAsync(bid, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await realtimeNotifier.NotifyBidPlacedAsync(
                new BidPlacedNotification(
                    lot.Id,
                    bid.Id,
                    bid.BidderId,
                    bidder?.ShortDisplayName ?? "Участник",
                    bid.Amount,
                    lot.CurrentPrice,
                    lot.BidCount,
                    lot.IsReserveMet,
                    lot.EndsAtUtc,
                    antiSniping,
                    bid.CreatedAtUtc),
                cancellationToken);

            return new PlaceBidResponseDto(
                bid.Id,
                BidStatus.Accepted.ToString(),
                bid.Amount,
                lot.CurrentPrice,
                lot.BidCount,
                lot.EndsAtUtc,
                antiSniping,
                "Ставка принята.");
        }

        // First bid on this lot -> SAGA deposit freeze ($50)
        var pendingResult = lot.CreatePendingDepositBid(
            request.BidderId,
            request.Amount,
            nowUtc,
            bidder?.AuctionBannedUntilUtc);

        if (pendingResult.IsFailure)
        {
            return pendingResult.Error;
        }

        var pendingBid = pendingResult.Value;
        await lotRepository.AddBidAsync(pendingBid, cancellationToken);

        await eventPublisher.PublishAsync(
            new FreezeDepositRequestedEvent(
                CorrelationId: Guid.NewGuid(),
                LotId: lot.Id,
                BidId: pendingBid.Id,
                UserId: request.BidderId,
                Role: DepositRole.Buyer,
                Amount: AuctionLot.FixedDepositAmount,
                IdempotencyKey: $"buyer-deposit:{lot.Id}:{request.BidderId}",
                RequestedAtUtc: nowUtc),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new PlaceBidResponseDto(
            pendingBid.Id,
            BidStatus.PendingDeposit.ToString(),
            pendingBid.Amount,
            lot.CurrentPrice,
            lot.BidCount,
            lot.EndsAtUtc,
            false,
            "Замораживаем задаток $50 для участия в лоте. Ставка будет применена автоматически.");
    }
}
