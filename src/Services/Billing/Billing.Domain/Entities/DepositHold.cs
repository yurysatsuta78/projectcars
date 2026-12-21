using Billing.Domain.Enums;
using Billing.Domain.Errors;
using BuildingBlocks.Domain;

namespace Billing.Domain.Entities;

public sealed class DepositHold
{
    public const decimal FixedDepositAmount = 50m;

    private DepositHold()
    {
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid LotId { get; private set; }
    public Guid? PaymentSessionId { get; private set; }
    public DepositHoldRole Role { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "USD";
    public DepositHoldStatus Status { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public string? CardLast4 { get; private set; }
    public string? GatewayReference { get; private set; }
    public string? ResolutionReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public static Result<DepositHold> Create(
        Guid userId,
        Guid lotId,
        DepositHoldRole role,
        decimal amount,
        string idempotencyKey,
        string? gatewayReference,
        string? cardLast4,
        Guid? paymentSessionId,
        DateTime nowUtc)
    {
        if (amount <= 0m)
        {
            return BillingErrors.InvalidAmount("Сумма задатка должна быть больше 0.");
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Error.Validation("Billing.InvalidIdempotencyKey", "IdempotencyKey is required.");
        }

        return new DepositHold
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            LotId = lotId,
            PaymentSessionId = paymentSessionId,
            Role = role,
            Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            Currency = "USD",
            Status = DepositHoldStatus.Frozen,
            IdempotencyKey = idempotencyKey.Trim(),
            CardLast4 = cardLast4,
            GatewayReference = gatewayReference,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };
    }

    public Result Release(string reason, DateTime nowUtc)
    {
        if (Status != DepositHoldStatus.Frozen)
        {
            return BillingErrors.DepositHoldAlreadyResolved(Id, Status.ToString());
        }

        Status = DepositHoldStatus.Released;
        ResolutionReason = reason;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result Capture(string reason, DateTime nowUtc)
    {
        if (Status != DepositHoldStatus.Frozen)
        {
            return BillingErrors.DepositHoldAlreadyResolved(Id, Status.ToString());
        }

        Status = DepositHoldStatus.Captured;
        ResolutionReason = reason;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }
}
