using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Billing.Infrastructure.Persistence.Repositories;

public sealed class WalletRepository(BillingDbContext dbContext) : IWalletRepository
{
    public Task<Wallet?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Wallets.FirstOrDefaultAsync(w => w.UserId == userId, cancellationToken);

    public async Task AddAsync(Wallet wallet, CancellationToken cancellationToken = default) =>
        await dbContext.Wallets.AddAsync(wallet, cancellationToken);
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

    public async Task<IReadOnlyList<DepositHold>> GetActiveHoldsByLotAsync(
        Guid lotId,
        CancellationToken cancellationToken = default) =>
        await dbContext.DepositHolds
            .Where(h => h.LotId == lotId && h.Status == DepositHoldStatus.Frozen)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(DepositHold hold, CancellationToken cancellationToken = default) =>
        await dbContext.DepositHolds.AddAsync(hold, cancellationToken);
}
