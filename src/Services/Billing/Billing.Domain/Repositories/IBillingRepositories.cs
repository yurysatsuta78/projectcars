using Billing.Domain.Entities;
using Billing.Domain.Enums;

namespace Billing.Domain.Repositories;

public interface IUserBillingProfileRepository
{
    Task<UserBillingProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(UserBillingProfile profile, CancellationToken cancellationToken = default);
}

public interface IPaymentSessionRepository
{
    Task<PaymentSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<PaymentSession?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);
    Task<PaymentSession?> GetLatestPendingForLotAsync(Guid userId, Guid lotId, CancellationToken cancellationToken = default);
    Task AddAsync(PaymentSession session, CancellationToken cancellationToken = default);
}

public interface IDepositHoldRepository
{
    Task<DepositHold?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);
    Task<DepositHold?> GetActiveHoldAsync(Guid userId, Guid lotId, DepositHoldRole role, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DepositHold>> GetActiveHoldsByUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DepositHold>> GetActiveHoldsByLotAsync(Guid lotId, CancellationToken cancellationToken = default);
    Task AddAsync(DepositHold hold, CancellationToken cancellationToken = default);
}

public interface IReceiptStore
{
    Task AppendAsync(TransactionReceipt receipt, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<TransactionReceipt> Items, long TotalCount)> GetByUserIdAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
