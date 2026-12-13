using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence.Repositories;

public sealed class BrandRepository(CatalogDbContext dbContext) : IBrandRepository
{
    public async Task<IReadOnlyList<Brand>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Brands.AsNoTracking().OrderBy(b => b.Name).ToListAsync(cancellationToken);

    public Task<Brand?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Brands.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public Task<Brand?> GetByIdWithHierarchyAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Brands
            .Include(b => b.Models)
            .ThenInclude(m => m.Generations)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLower();
        return dbContext.Brands.AnyAsync(
            b => b.Name.ToLower() == normalized && (!excludeId.HasValue || b.Id != excludeId.Value),
            cancellationToken);
    }

    public async Task AddAsync(Brand brand, CancellationToken cancellationToken = default) =>
        await dbContext.Brands.AddAsync(brand, cancellationToken);

    public void Remove(Brand brand) => dbContext.Brands.Remove(brand);
}

public sealed class ModelRepository(CatalogDbContext dbContext) : IModelRepository
{
    public async Task<IReadOnlyList<Model>> GetAllAsync(Guid? brandId = null, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Models.AsNoTracking();
        if (brandId.HasValue)
        {
            query = query.Where(m => m.BrandId == brandId.Value);
        }

        return await query.OrderBy(m => m.Name).ToListAsync(cancellationToken);
    }

    public Task<Model?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Models.Include(m => m.Brand).FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<Model?> GetByIdWithGenerationsAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Models
            .Include(m => m.Generations)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(Guid brandId, string name, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLower();
        return dbContext.Models.AnyAsync(
            m => m.BrandId == brandId && m.Name.ToLower() == normalized && (!excludeId.HasValue || m.Id != excludeId.Value),
            cancellationToken);
    }

    public async Task AddAsync(Model model, CancellationToken cancellationToken = default) =>
        await dbContext.Models.AddAsync(model, cancellationToken);

    public void Remove(Model model) => dbContext.Models.Remove(model);
}

public sealed class GenerationRepository(CatalogDbContext dbContext) : IGenerationRepository
{
    public async Task<IReadOnlyList<Generation>> GetAllAsync(Guid? modelId = null, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Generations.AsNoTracking();
        if (modelId.HasValue)
        {
            query = query.Where(g => g.ModelId == modelId.Value);
        }

        return await query.OrderBy(g => g.StartYear).ThenBy(g => g.Name).ToListAsync(cancellationToken);
    }

    public Task<Generation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Generations
            .Include(g => g.Model)
            .ThenInclude(m => m!.Brand)
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(Guid modelId, string name, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLower();
        return dbContext.Generations.AnyAsync(
            g => g.ModelId == modelId && g.Name.ToLower() == normalized && (!excludeId.HasValue || g.Id != excludeId.Value),
            cancellationToken);
    }

    public async Task AddAsync(Generation generation, CancellationToken cancellationToken = default) =>
        await dbContext.Generations.AddAsync(generation, cancellationToken);

    public void Remove(Generation generation) => dbContext.Generations.Remove(generation);
}

public sealed class RegionRepository(CatalogDbContext dbContext) : IRegionRepository
{
    public async Task<IReadOnlyList<Region>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Regions.AsNoTracking().OrderBy(r => r.Name).ToListAsync(cancellationToken);

    public Task<Region?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Regions.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLower();
        return dbContext.Regions.AnyAsync(
            r => r.Name.ToLower() == normalized && (!excludeId.HasValue || r.Id != excludeId.Value),
            cancellationToken);
    }

    public async Task AddAsync(Region region, CancellationToken cancellationToken = default) =>
        await dbContext.Regions.AddAsync(region, cancellationToken);

    public void Remove(Region region) => dbContext.Regions.Remove(region);
}

public sealed class CityRepository(CatalogDbContext dbContext) : ICityRepository
{
    public async Task<IReadOnlyList<City>> GetAllAsync(Guid? regionId = null, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Cities.AsNoTracking();
        if (regionId.HasValue)
        {
            query = query.Where(c => c.RegionId == regionId.Value);
        }

        return await query.OrderBy(c => c.Name).ToListAsync(cancellationToken);
    }

    public Task<City?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Cities.Include(c => c.Region).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(Guid regionId, string name, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLower();
        return dbContext.Cities.AnyAsync(
            c => c.RegionId == regionId && c.Name.ToLower() == normalized && (!excludeId.HasValue || c.Id != excludeId.Value),
            cancellationToken);
    }

    public async Task AddAsync(City city, CancellationToken cancellationToken = default) =>
        await dbContext.Cities.AddAsync(city, cancellationToken);

    public void Remove(City city) => dbContext.Cities.Remove(city);
}
