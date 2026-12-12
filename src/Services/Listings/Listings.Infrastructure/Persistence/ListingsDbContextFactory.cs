using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Listings.Infrastructure.Persistence;

public sealed class ListingsDbContextFactory : IDesignTimeDbContextFactory<ListingsDbContext>
{
    public ListingsDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ListingsDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=listings_db;Username=postgres;Password=design_time_only");
        return new ListingsDbContext(optionsBuilder.Options);
    }
}
