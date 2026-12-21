using Auctions.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Auctions.Infrastructure.Persistence.Configurations;

public sealed class AuctionLotConfiguration : IEntityTypeConfiguration<AuctionLot>
{
    public void Configure(EntityTypeBuilder<AuctionLot> builder)
    {
        builder.ToTable("auction_lots");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.EngineType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.TransmissionType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.DriveTrain).HasMaxLength(100).IsRequired();
        builder.Property(x => x.BodyType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Color).HasMaxLength(100).IsRequired();
        builder.Property(x => x.InteriorColor).HasMaxLength(100);
        builder.Property(x => x.InteriorMaterial).HasMaxLength(100);
        builder.Property(x => x.CarState).HasMaxLength(100);
        builder.Property(x => x.RegistrationCountry).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(5000).IsRequired();
        builder.OwnsOne(x => x.Options, o => o.ToJson("options"));

        builder.Property(x => x.Vin).HasMaxLength(17);
        builder.Property(x => x.VinPlateImageUrl).HasMaxLength(1000);
        builder.Property(x => x.ModerationComment).HasMaxLength(1000);
        builder.Property(x => x.DealConfirmationCode).HasMaxLength(12);

        builder.Property(x => x.StartPrice).HasPrecision(18, 2);
        builder.Property(x => x.BidStep).HasPrecision(18, 2);
        builder.Property(x => x.ReservePrice).HasPrecision(18, 2);
        builder.Property(x => x.DepositAmount).HasPrecision(18, 2);
        builder.Property(x => x.CurrentPrice).HasPrecision(18, 2);

        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasOne(x => x.Generation)
            .WithMany()
            .HasForeignKey(x => x.GenerationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.City)
            .WithMany()
            .HasForeignKey(x => x.CityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Seller)
            .WithMany()
            .HasForeignKey(x => x.SellerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CurrentWinner)
            .WithMany()
            .HasForeignKey(x => x.CurrentWinnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Images)
            .WithOne()
            .HasForeignKey(i => i.LotId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Bids)
            .WithOne()
            .HasForeignKey(b => b.LotId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Questions)
            .WithOne()
            .HasForeignKey(q => q.LotId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Disputes)
            .WithOne()
            .HasForeignKey(d => d.LotId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Images).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Bids).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Questions).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Disputes).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.Status, x.EndsAtUtc });
        builder.HasIndex(x => new { x.Status, x.StartsAtUtc });
        builder.HasIndex(x => x.SellerId);
        builder.HasIndex(x => x.CurrentWinnerId);
        builder.HasIndex(x => x.ModeratedAtUtc);
    }
}

public sealed class AuctionLotImageConfiguration : IEntityTypeConfiguration<AuctionLotImage>
{
    public void Configure(EntityTypeBuilder<AuctionLotImage> builder)
    {
        builder.ToTable("auction_lot_images");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ImageUrl).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => new { x.LotId, x.SortOrder });
    }
}

public sealed class BidConfiguration : IEntityTypeConfiguration<Bid>
{
    public void Configure(EntityTypeBuilder<Bid> builder)
    {
        builder.ToTable("auction_bids");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.RejectionReason).HasMaxLength(1000);

        builder.HasOne(x => x.Bidder)
            .WithMany()
            .HasForeignKey(x => x.BidderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.LotId, x.CreatedAtUtc });
        builder.HasIndex(x => new { x.LotId, x.BidderId, x.Status });
    }
}

public sealed class LotQuestionConfiguration : IEntityTypeConfiguration<LotQuestion>
{
    public void Configure(EntityTypeBuilder<LotQuestion> builder)
    {
        builder.ToTable("auction_questions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.QuestionText).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.AnswerText).HasMaxLength(1500);

        builder.HasOne(x => x.Author)
            .WithMany()
            .HasForeignKey(x => x.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.LotId, x.CreatedAtUtc });
    }
}

public sealed class AuctionDisputeConfiguration : IEntityTypeConfiguration<AuctionDispute>
{
    public void Configure(EntityTypeBuilder<AuctionDispute> builder)
    {
        builder.ToTable("auction_disputes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Reason).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.CounterpartyResponse).HasMaxLength(2000);
        builder.Property(x => x.ResolutionComment).HasMaxLength(2000);
        builder.Property(x => x.EvidenceImageUrls).HasColumnType("text[]");
        builder.Property(x => x.CounterpartyEvidenceImageUrls).HasColumnType("text[]");
        builder.HasIndex(x => new { x.LotId, x.Status });
    }
}

public sealed class BidderLotDepositConfiguration : IEntityTypeConfiguration<BidderLotDeposit>
{
    public void Configure(EntityTypeBuilder<BidderLotDeposit> builder)
    {
        builder.ToTable("bidder_lot_deposits");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.LotId, x.UserId }).IsUnique();
    }
}

public sealed class GenerationReplicaConfiguration : IEntityTypeConfiguration<GenerationReplica>
{
    public void Configure(EntityTypeBuilder<GenerationReplica> builder)
    {
        builder.ToTable("generation_replicas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.GenerationName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.ModelName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.BrandName).HasMaxLength(150).IsRequired();
        builder.HasIndex(x => x.BrandId);
        builder.HasIndex(x => x.ModelId);
    }
}

public sealed class CityReplicaConfiguration : IEntityTypeConfiguration<CityReplica>
{
    public void Configure(EntityTypeBuilder<CityReplica> builder)
    {
        builder.ToTable("city_replicas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CityName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.RegionName).HasMaxLength(150).IsRequired();
        builder.HasIndex(x => x.RegionId);
    }
}

public sealed class UserReplicaConfiguration : IEntityTypeConfiguration<UserReplica>
{
    public void Configure(EntityTypeBuilder<UserReplica> builder)
    {
        builder.ToTable("user_replicas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Surname).HasMaxLength(100).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(32).IsRequired();
        builder.Property(x => x.BanReason).HasMaxLength(500);
        builder.HasIndex(x => x.AuctionBannedUntilUtc);
    }
}
