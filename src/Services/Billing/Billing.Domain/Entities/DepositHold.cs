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
    public DepositHoldRole Role { get; private set; }
    public decimal Amount { get; private set; }
    public DepositHoldStatus Status { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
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
        DateTime nowUtc)
    {
        if (amount <= 0m)
        {
            return BillingErrors.InvalidAmount("Deposit amount must be greater than zero.");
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
            Role = role,
            Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            Status = DepositHoldStatus.Frozen,
            IdempotencyKey = idempotencyKey.Trim(),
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
