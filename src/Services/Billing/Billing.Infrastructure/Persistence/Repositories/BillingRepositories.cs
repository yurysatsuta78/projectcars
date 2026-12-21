using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Billing.Infrastructure.Persistence.Repositories;

public sealed class UserBillingProfileRepository(BillingDbContext dbContext) : IUserBillingProfileRepository
{
    public Task<UserBillingProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.UserBillingProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public async Task AddAsync(UserBillingProfile profile, CancellationToken cancellationToken = default) =>
        await dbContext.UserBillingProfiles.AddAsync(profile, cancellationToken);
}

public sealed class PaymentSessionRepository(BillingDbContext dbContext) : IPaymentSessionRepository
{
    public Task<PaymentSession?> GetByIdAsync(Guid sessionId, CancellationToken cancellationToken = default) =>
        dbContext.PaymentSessions.FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken);

    public Task<PaymentSession?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
        dbContext.PaymentSessions.FirstOrDefaultAsync(s => s.IdempotencyKey == idempotencyKey, cancellationToken);

    public Task<PaymentSession?> GetLatestPendingForLotAsync(Guid userId, Guid lotId, CancellationToken cancellationToken = default) =>
        dbContext.PaymentSessions
            .Where(s => s.UserId == userId && s.LotId == lotId && s.Status == PaymentSessionStatus.Pending)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task AddAsync(PaymentSession session, CancellationToken cancellationToken = default) =>
        await dbContext.PaymentSessions.AddAsync(session, cancellationToken);
}

public sealed class DepositHoldRepository(BillingDbContext dbContext) : IDepositHoldRepository
{
    public Task<DepositHold?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
        dbContext.DepositHolds.FirstOrDefaultAsync(h => h.IdempotencyKey == idempotencyKey, cancellationToken);

    public Task<DepositHold?> GetActiveHoldAsync(
        Guid userId,
        Guid lotId,
        DepositHoldRole role,
        CancellationToken cancellationToken = default) =>
        dbContext.DepositHolds.FirstOrDefaultAsync(
            h => h.UserId == userId &&
                 h.LotId == lotId &&
                 h.Role == role &&
                 h.Status == DepositHoldStatus.Frozen,
            cancellationToken);

    public async Task<IReadOnlyList<DepositHold>> GetActiveHoldsByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        await dbContext.DepositHolds
            .AsNoTracking()
            .Where(h => h.UserId == userId && h.Status == DepositHoldStatus.Frozen)
            .OrderByDescending(h => h.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DepositHold>> GetActiveHoldsByLotAsync(
        Guid lotId,
        CancellationToken cancellationToken = default) =>
        await dbContext.DepositHolds
            .Where(h => h.LotId == lotId && h.Status == DepositHoldStatus.Frozen)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(DepositHold hold, CancellationToken cancellationToken = default) =>
        await dbContext.DepositHolds.AddAsync(hold, cancellationToken);
}
