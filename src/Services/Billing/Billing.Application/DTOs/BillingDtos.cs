using Billing.Domain.Entities;

namespace Billing.Application.DTOs;

public sealed record ActiveDepositHoldDto(
    Guid Id,
    Guid LotId,
    string Role,
    decimal Amount,
    string Currency,
    string? CardLast4,
    DateTime CreatedAtUtc);

public sealed record BillingOverviewDto(
    Guid UserId,
    decimal TotalFrozenAmount,
    string Currency,
    DateTime? AuctionBannedUntilUtc,
    string? BanReason,
    bool IsAuctionBanned,
    IReadOnlyList<ActiveDepositHoldDto> ActiveHolds);

public sealed record PaymentSessionDto(
    Guid SessionId,
    Guid LotId,
    Guid? BidId,
    string Role,
    decimal Amount,
    string Currency,
    string Status,
    string CheckoutUrl,
    string? CardLast4,
    string? FailureReason,
    DateTime ExpiresAtUtc,
    DateTime CreatedAtUtc,
    bool AlreadyAuthorized = false,
    Guid? ExistingHoldId = null)
{
    public static PaymentSessionDto FromEntity(PaymentSession session) =>
        new(
            SessionId: session.Id,
            LotId: session.LotId,
            BidId: session.BidId,
            Role: session.Role.ToString(),
            Amount: session.Amount,
            Currency: session.Currency,
            Status: session.Status.ToString(),
            CheckoutUrl: $"/checkout/{session.Id}",
            CardLast4: session.CardLast4,
            FailureReason: session.FailureReason,
            ExpiresAtUtc: session.ExpiresAtUtc,
            CreatedAtUtc: session.CreatedAtUtc);
}

public sealed record CheckoutWebhookResultDto(
    Guid SessionId,
    Guid LotId,
    string Status,
    string? CardLast4,
    string? Message);

public sealed record TransactionReceiptDto(
    Guid Id,
    Guid? LotId,
    Guid? HoldId,
    string Type,
    decimal Amount,
    string Currency,
    string Description,
    string? CardLast4,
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
            receipt.CardLast4,
            receipt.TimestampUtc);
}

public sealed record PagedTransactionsDto(
    IReadOnlyList<TransactionReceiptDto> Items,
    int Page,
    int PageSize,
    long TotalCount,
    int TotalPages);
