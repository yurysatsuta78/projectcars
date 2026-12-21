using Billing.Domain.Entities;
using BuildingBlocks.Domain;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Billing.Infrastructure.Persistence;

public sealed class BillingDbContext(DbContextOptions<BillingDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<UserBillingProfile> UserBillingProfiles => Set<UserBillingProfile>();
    public DbSet<PaymentSession> PaymentSessions => Set<PaymentSession>();
    public DbSet<DepositHold> DepositHolds => Set<DepositHold>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BillingDbContext).Assembly);
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}
