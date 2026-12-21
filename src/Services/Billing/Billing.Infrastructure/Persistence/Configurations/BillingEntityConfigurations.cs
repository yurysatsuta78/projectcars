using Billing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Billing.Infrastructure.Persistence.Configurations;

public sealed class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.ToTable("wallets");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.UserId).IsRequired();
        builder.HasIndex(w => w.UserId).IsUnique();

        builder.Property(w => w.AvailableBalance)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(w => w.FrozenBalance)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(w => w.Currency)
            .HasMaxLength(8)
            .IsRequired();

        builder.Property(w => w.BanReason)
            .HasMaxLength(500);

        builder.Property(w => w.RowVersion)
            .IsRowVersion();
    }
}

public sealed class DepositHoldConfiguration : IEntityTypeConfiguration<DepositHold>
{
    public void Configure(EntityTypeBuilder<DepositHold> builder)
    {
        builder.ToTable("deposit_holds");
        builder.HasKey(h => h.Id);

        builder.Property(h => h.UserId).IsRequired();
        builder.Property(h => h.LotId).IsRequired();
        builder.Property(h => h.Role).IsRequired();
        builder.Property(h => h.Status).IsRequired();

        builder.Property(h => h.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(h => h.IdempotencyKey)
            .HasMaxLength(200)
            .IsRequired();
        builder.HasIndex(h => h.IdempotencyKey).IsUnique();

        builder.Property(h => h.GatewayReference)
            .HasMaxLength(200);

        builder.Property(h => h.ResolutionReason)
            .HasMaxLength(500);

        builder.HasIndex(h => new { h.LotId, h.Status });
        builder.HasIndex(h => new { h.UserId, h.LotId, h.Role, h.Status });
    }
}
