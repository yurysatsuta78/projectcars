using Billing.Domain.Errors;
using BuildingBlocks.Domain;

namespace Billing.Domain.Entities;

public sealed class Wallet
{
    public const string DefaultCurrency = "USD";

    private Wallet()
    {
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public decimal AvailableBalance { get; private set; }
    public decimal FrozenBalance { get; private set; }
    public string Currency { get; private set; } = DefaultCurrency;
    public DateTime? AuctionBannedUntilUtc { get; private set; }
    public string? BanReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public uint RowVersion { get; private set; }

    public static Wallet Create(Guid userId, DateTime nowUtc, string currency = DefaultCurrency)
    {
        return new Wallet
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            AvailableBalance = 0m,
            FrozenBalance = 0m,
            Currency = string.IsNullOrWhiteSpace(currency) ? DefaultCurrency : currency.Trim().ToUpperInvariant(),
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };
    }

    public bool IsAuctionBanned(DateTime nowUtc) =>
        AuctionBannedUntilUtc.HasValue && AuctionBannedUntilUtc.Value > nowUtc;

    public Result TopUp(decimal amount, DateTime nowUtc)
    {
        if (amount <= 0m)
        {
            return BillingErrors.InvalidAmount("Top-up amount must be greater than zero.");
        }

        AvailableBalance += decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result Freeze(decimal amount, DateTime nowUtc)
    {
        if (IsAuctionBanned(nowUtc))
        {
            return BillingErrors.UserAuctionBanned(AuctionBannedUntilUtc!.Value);
        }

        if (amount <= 0m)
        {
            return BillingErrors.InvalidAmount("Freeze amount must be greater than zero.");
        }

        var normalized = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (AvailableBalance < normalized)
        {
            return BillingErrors.InsufficientFunds(normalized, AvailableBalance);
        }

        AvailableBalance -= normalized;
        FrozenBalance += normalized;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result Release(decimal amount, DateTime nowUtc)
    {
        if (amount <= 0m)
        {
            return BillingErrors.InvalidAmount("Release amount must be greater than zero.");
        }

        var normalized = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (FrozenBalance < normalized)
        {
            return BillingErrors.InsufficientFrozenFunds(normalized, FrozenBalance);
        }

        FrozenBalance -= normalized;
        AvailableBalance += normalized;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result Capture(decimal amount, DateTime nowUtc)
    {
        if (amount <= 0m)
        {
            return BillingErrors.InvalidAmount("Capture amount must be greater than zero.");
        }

        var normalized = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (FrozenBalance < normalized)
        {
            return BillingErrors.InsufficientFrozenFunds(normalized, FrozenBalance);
        }

        FrozenBalance -= normalized;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public void SetAuctionBan(DateTime? bannedUntilUtc, string? reason, DateTime nowUtc)
    {
        AuctionBannedUntilUtc = bannedUntilUtc;
        BanReason = bannedUntilUtc.HasValue ? reason?.Trim() : null;
        UpdatedAtUtc = nowUtc;
    }
}
