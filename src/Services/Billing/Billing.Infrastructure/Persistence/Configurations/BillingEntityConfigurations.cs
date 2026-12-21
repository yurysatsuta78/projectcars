using Billing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Billing.Infrastructure.Persistence.Configurations;

public sealed class UserBillingProfileConfiguration : IEntityTypeConfiguration<UserBillingProfile>
{
    public void Configure(EntityTypeBuilder<UserBillingProfile> builder)
    {
        builder.ToTable("user_billing_profiles");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.UserId).IsRequired();
        builder.HasIndex(p => p.UserId).IsUnique();
        builder.Property(p => p.BanReason).HasMaxLength(500);
    }
}

public sealed class PaymentSessionConfiguration : IEntityTypeConfiguration<PaymentSession>
{
    public void Configure(EntityTypeBuilder<PaymentSession> builder)
    {
        builder.ToTable("payment_sessions");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.UserId).IsRequired();
        builder.Property(s => s.LotId).IsRequired();
        builder.Property(s => s.Role).IsRequired();
        builder.Property(s => s.Status).IsRequired();

        builder.Property(s => s.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(s => s.Currency).HasMaxLength(8).IsRequired();
        builder.Property(s => s.IdempotencyKey).HasMaxLength(200).IsRequired();
        builder.HasIndex(s => s.IdempotencyKey).IsUnique();

        builder.Property(s => s.CardLast4).HasMaxLength(4);
        builder.Property(s => s.FailureReason).HasMaxLength(500);

        builder.HasIndex(s => new { s.UserId, s.LotId, s.Status });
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

        builder.Property(h => h.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(h => h.Currency).HasMaxLength(8).IsRequired();

        builder.Property(h => h.IdempotencyKey).HasMaxLength(200).IsRequired();
        builder.HasIndex(h => h.IdempotencyKey).IsUnique();

        builder.Property(h => h.CardLast4).HasMaxLength(4);
        builder.Property(h => h.GatewayReference).HasMaxLength(200);
        builder.Property(h => h.ResolutionReason).HasMaxLength(500);

        builder.HasIndex(h => new { h.LotId, h.Status });
        builder.HasIndex(h => new { h.UserId, h.Status });
        builder.HasIndex(h => new { h.UserId, h.LotId, h.Role, h.Status });
    }
}
