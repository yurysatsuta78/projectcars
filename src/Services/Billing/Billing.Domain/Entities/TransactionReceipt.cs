using Billing.Domain.Enums;

namespace Billing.Domain.Entities;

public sealed record TransactionReceipt(
    Guid Id,
    Guid UserId,
    Guid? LotId,
    Guid? HoldId,
    ReceiptType Type,
    decimal Amount,
    string Currency,
    string Description,
    string IdempotencyKey,
    string? GatewayReference,
    decimal BalanceAfterAvailable,
    decimal BalanceAfterFrozen,
    DateTime TimestampUtc);
