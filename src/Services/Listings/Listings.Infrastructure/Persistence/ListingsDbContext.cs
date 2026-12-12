using BuildingBlocks.Domain;
using Listings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Listings.Infrastructure.Persistence;

public sealed class ListingsDbContext(DbContextOptions<ListingsDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<CarImage> CarImages => Set<CarImage>();
    public DbSet<UserFavouriteCar> FavouriteCars => Set<UserFavouriteCar>();
    public DbSet<GenerationReplica> Generations => Set<GenerationReplica>();
    public DbSet<CityReplica> Cities => Set<CityReplica>();
    public DbSet<SellerReplica> Sellers => Set<SellerReplica>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ListingsDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
