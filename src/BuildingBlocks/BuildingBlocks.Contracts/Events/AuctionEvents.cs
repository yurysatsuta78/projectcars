namespace BuildingBlocks.Contracts.Events;

public enum DepositRole
{
    Buyer = 1,
    Seller = 2
}

public enum AuctionOutcome
{
    NoBids = 1,
    ReserveNotMet = 2,
    PendingConfirmation = 3,
    Cancelled = 4
}

public sealed record FreezeDepositRequestedEvent(
    Guid CorrelationId,
    Guid LotId,
    Guid? BidId,
    Guid UserId,
    DepositRole Role,
    decimal Amount,
    string IdempotencyKey,
    DateTime RequestedAtUtc);

public sealed record DepositFrozenEvent(
    Guid CorrelationId,
    Guid LotId,
    Guid? BidId,
    Guid UserId,
    DepositRole Role,
    decimal Amount,
    Guid HoldId,
    DateTime FrozenAtUtc);

public sealed record DepositFreezeFailedEvent(
    Guid CorrelationId,
    Guid LotId,
    Guid? BidId,
    Guid UserId,
    DepositRole Role,
    decimal Amount,
    string ReasonCode,
    string Reason,
    DateTime FailedAtUtc);

public sealed record AuctionEndedEvent(
    Guid LotId,
    AuctionOutcome Outcome,
    Guid SellerId,
    Guid? WinnerId,
    IReadOnlyList<Guid> LoserUserIds,
    bool ReleaseSellerDeposit,
    DateTime EndedAtUtc);

public sealed record ReleaseDepositRequestedEvent(
    Guid LotId,
    Guid UserId,
    DepositRole Role,
    string Reason,
    string IdempotencyKey,
    DateTime RequestedAtUtc);

public sealed record CaptureDepositRequestedEvent(
    Guid LotId,
    Guid UserId,
    DepositRole Role,
    string Reason,
    string IdempotencyKey,
    DateTime RequestedAtUtc);

public sealed record UserAuctionBanChangedEvent(
    Guid UserId,
    DateTime? BannedUntilUtc,
    string? Reason,
    DateTime ChangedAtUtc);
