using Billing.Domain.Entities;

namespace Billing.Application.DTOs;

public sealed record WalletDto(
    Guid UserId,
    decimal AvailableBalance,
    decimal FrozenBalance,
    string Currency,
    DateTime? AuctionBannedUntilUtc,
    string? BanReason,
    bool IsAuctionBanned)
{
    public static WalletDto FromEntity(Wallet wallet, DateTime nowUtc) =>
        new(
            wallet.UserId,
            wallet.AvailableBalance,
            wallet.FrozenBalance,
            wallet.Currency,
            wallet.AuctionBannedUntilUtc,
            wallet.BanReason,
            wallet.IsAuctionBanned(nowUtc));
}

public sealed record TransactionReceiptDto(
    Guid Id,
    Guid? LotId,
    Guid? HoldId,
    string Type,
    decimal Amount,
    string Currency,
    string Description,
    decimal BalanceAfterAvailable,
    decimal BalanceAfterFrozen,
    DateTime TimestampUtc)
{
    public static TransactionReceiptDto FromEntity(TransactionReceipt receipt) =>
        new(
            receipt.Id,
            receipt.LotId,
            receipt.HoldId,
            receipt.Type.ToString(),
            receipt.Amount,
            receipt.Currency,
            receipt.Description,
            receipt.BalanceAfterAvailable,
            receipt.BalanceAfterFrozen,
            receipt.TimestampUtc);
}

public sealed record PagedTransactionsDto(
    IReadOnlyList<TransactionReceiptDto> Items,
    int Page,
    int PageSize,
    long TotalCount,
    int TotalPages);

public sealed record FreezeDepositResult(
    Guid HoldId,
    decimal Amount,
    DateTime FrozenAtUtc);
