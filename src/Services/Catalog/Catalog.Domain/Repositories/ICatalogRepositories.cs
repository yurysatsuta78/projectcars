using Catalog.Domain.Entities;

namespace Catalog.Domain.Repositories;

public interface IBrandRepository
{
    Task<IReadOnlyList<Brand>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Brand?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Brand?> GetByIdWithHierarchyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string name, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task AddAsync(Brand brand, CancellationToken cancellationToken = default);
    void Remove(Brand brand);
}

public interface IModelRepository
{
    Task<IReadOnlyList<Model>> GetAllAsync(Guid? brandId = null, CancellationToken cancellationToken = default);
    Task<Model?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Model?> GetByIdWithGenerationsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(Guid brandId, string name, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task AddAsync(Model model, CancellationToken cancellationToken = default);
    void Remove(Model model);
}

public interface IGenerationRepository
{
    Task<IReadOnlyList<Generation>> GetAllAsync(Guid? modelId = null, CancellationToken cancellationToken = default);
    Task<Generation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(Guid modelId, string name, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task AddAsync(Generation generation, CancellationToken cancellationToken = default);
    void Remove(Generation generation);
}

public interface IRegionRepository
{
    Task<IReadOnlyList<Region>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Region?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string name, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task AddAsync(Region region, CancellationToken cancellationToken = default);
    void Remove(Region region);
}

public interface ICityRepository
{
    Task<IReadOnlyList<City>> GetAllAsync(Guid? regionId = null, CancellationToken cancellationToken = default);
    Task<City?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(Guid regionId, string name, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task AddAsync(City city, CancellationToken cancellationToken = default);
    void Remove(City city);
}
