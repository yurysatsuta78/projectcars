using Auctions.Domain.Entities;
using BuildingBlocks.Domain;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Auctions.Infrastructure.Persistence;

public sealed class AuctionsDbContext(DbContextOptions<AuctionsDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<AuctionLot> AuctionLots => Set<AuctionLot>();
    public DbSet<AuctionLotImage> AuctionLotImages => Set<AuctionLotImage>();
    public DbSet<Bid> Bids => Set<Bid>();
    public DbSet<LotQuestion> LotQuestions => Set<LotQuestion>();
    public DbSet<AuctionDispute> AuctionDisputes => Set<AuctionDispute>();
    public DbSet<BidderLotDeposit> BidderLotDeposits => Set<BidderLotDeposit>();
    public DbSet<GenerationReplica> Generations => Set<GenerationReplica>();
    public DbSet<CityReplica> Cities => Set<CityReplica>();
    public DbSet<UserReplica> Users => Set<UserReplica>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuctionsDbContext).Assembly);
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}

public sealed class AuctionsDbContextFactory : IDesignTimeDbContextFactory<AuctionsDbContext>
{
    public AuctionsDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AuctionsDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=auctions_db;Username=postgres;Password=postgres");
        return new AuctionsDbContext(optionsBuilder.Options);
    }
}
