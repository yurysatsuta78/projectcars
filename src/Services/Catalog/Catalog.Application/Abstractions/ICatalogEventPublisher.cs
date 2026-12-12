namespace Catalog.Application.Abstractions;

public interface ICatalogEventPublisher
{
    Task PublishAsync<TEvent>(TEvent message, CancellationToken cancellationToken = default)
        where TEvent : class;
}

public static class CatalogCacheKeys
{
    public const string BrandsAll = "catalog:brands:all";
    public const string ModelsAll = "catalog:models:all";
    public static string ModelsByBrand(Guid brandId) => $"catalog:models:brand:{brandId}";
    public const string GenerationsAll = "catalog:generations:all";
    public static string GenerationsByModel(Guid modelId) => $"catalog:generations:model:{modelId}";
    public const string RegionsAll = "catalog:regions:all";
    public const string CitiesAll = "catalog:cities:all";
    public static string CitiesByRegion(Guid regionId) => $"catalog:cities:region:{regionId}";
}
