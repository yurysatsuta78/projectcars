using Billing.Domain.Enums;
using Billing.Domain.Errors;
using BuildingBlocks.Domain;

namespace Billing.Domain.Entities;

public sealed class UserBillingProfile
{
    private UserBillingProfile()
    {
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime? AuctionBannedUntilUtc { get; private set; }
    public string? BanReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public static UserBillingProfile Create(Guid userId, DateTime nowUtc) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };

    public bool IsAuctionBanned(DateTime nowUtc) =>
        AuctionBannedUntilUtc.HasValue && AuctionBannedUntilUtc.Value > nowUtc;

    public void SetAuctionBan(DateTime? bannedUntilUtc, string? reason, DateTime nowUtc)
    {
        AuctionBannedUntilUtc = bannedUntilUtc;
        BanReason = bannedUntilUtc.HasValue ? reason?.Trim() : null;
        UpdatedAtUtc = nowUtc;
    }
}

public sealed class PaymentSession
{
    public const string DefaultCurrency = "USD";
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(15);

    private PaymentSession()
    {
    }

    public Guid Id { get; private set; }
    public Guid CorrelationId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid LotId { get; private set; }
    public Guid? BidId { get; private set; }
    public DepositHoldRole Role { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = DefaultCurrency;
    public string IdempotencyKey { get; private set; } = string.Empty;
    public PaymentSessionStatus Status { get; private set; }
    public string? CardLast4 { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }

    public static Result<PaymentSession> Create(
        Guid correlationId,
        Guid userId,
        Guid lotId,
        Guid? bidId,
        DepositHoldRole role,
        decimal amount,
        string idempotencyKey,
        DateTime nowUtc)
    {
        if (amount <= 0m)
        {
            return BillingErrors.InvalidAmount();
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Error.Validation("Billing.InvalidIdempotencyKey", "IdempotencyKey is required.");
        }

        return new PaymentSession
        {
            Id = Guid.NewGuid(),
            CorrelationId = correlationId == Guid.Empty ? Guid.NewGuid() : correlationId,
            UserId = userId,
            LotId = lotId,
            BidId = bidId,
            Role = role,
            Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            Currency = DefaultCurrency,
            IdempotencyKey = idempotencyKey.Trim(),
            Status = PaymentSessionStatus.Pending,
            ExpiresAtUtc = nowUtc.Add(SessionLifetime),
            CreatedAtUtc = nowUtc
        };
    }

    public void AttachBidId(Guid? bidId)
    {
        if (bidId.HasValue && !BidId.HasValue)
        {
            BidId = bidId;
        }
    }

    public Result MarkAuthorized(string cardLast4, DateTime nowUtc)
    {
        if (Status != PaymentSessionStatus.Pending)
        {
            return BillingErrors.PaymentSessionNotPending(Status.ToString());
        }

        if (nowUtc > ExpiresAtUtc)
        {
            Status = PaymentSessionStatus.Expired;
            CompletedAtUtc = nowUtc;
            return BillingErrors.PaymentSessionExpired();
        }

        Status = PaymentSessionStatus.Authorized;
        CardLast4 = cardLast4;
        CompletedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result MarkDeclined(string reason, string? cardLast4, DateTime nowUtc)
    {
        if (Status != PaymentSessionStatus.Pending)
        {
            return BillingErrors.PaymentSessionNotPending(Status.ToString());
        }

        Status = PaymentSessionStatus.Declined;
        CardLast4 = cardLast4;
        FailureReason = reason;
        CompletedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result MarkCancelled(DateTime nowUtc)
    {
        if (Status != PaymentSessionStatus.Pending)
        {
            return BillingErrors.PaymentSessionNotPending(Status.ToString());
        }

        Status = PaymentSessionStatus.Cancelled;
        FailureReason = "Оплата отменена пользователем.";
        CompletedAtUtc = nowUtc;
        return Result.Success();
    }
}
