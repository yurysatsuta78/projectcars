using Auctions.Application.DTOs;

namespace Auctions.Application.Abstractions;

public interface IDistributedLockService
{
    Task<IAsyncDisposable?> AcquireAsync(
        string resourceKey,
        TimeSpan expiry,
        TimeSpan waitTime,
        CancellationToken cancellationToken = default);
}

public interface IAuctionEventPublisher
{
    Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class;
}

public sealed record BidPlacedNotification(
    Guid LotId,
    Guid BidId,
    Guid BidderId,
    string BidderShortName,
    decimal Amount,
    decimal CurrentPrice,
    int BidCount,
    bool IsReserveMet,
    DateTime EndsAtUtc,
    bool AntiSnipingTriggered,
    DateTime CreatedAtUtc);

public sealed record BidRejectedNotification(
    Guid LotId,
    Guid? BidId,
    decimal Amount,
    string ReasonCode,
    string Reason,
    bool DepositKeptActive,
    DateTime OccurredAtUtc);

public sealed record LotStatusChangedNotification(
    Guid LotId,
    string Status,
    decimal CurrentPrice,
    int BidCount,
    Guid? CurrentWinnerId,
    DateTime EndsAtUtc,
    DateTime OccurredAtUtc);

public interface IAuctionRealtimeNotifier
{
    Task NotifyBidPlacedAsync(BidPlacedNotification notification, CancellationToken cancellationToken = default);
    Task NotifyBidRejectedAsync(Guid userId, BidRejectedNotification notification, CancellationToken cancellationToken = default);
    Task NotifyLotStatusChangedAsync(LotStatusChangedNotification notification, CancellationToken cancellationToken = default);
    Task NotifyQuestionUpdatedAsync(Guid lotId, LotQuestionDto question, CancellationToken cancellationToken = default);
}
