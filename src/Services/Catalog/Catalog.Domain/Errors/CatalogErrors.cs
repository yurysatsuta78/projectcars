using BuildingBlocks.Domain;

namespace Catalog.Domain.Errors;

public static class CatalogErrors
{
    public static readonly Error BrandNotFound = Error.NotFound("Catalog.BrandNotFound", "Brand was not found.");
    public static readonly Error BrandAlreadyExists = Error.Conflict("Catalog.BrandAlreadyExists", "Brand with this name already exists.");

    public static readonly Error ModelNotFound = Error.NotFound("Catalog.ModelNotFound", "Model was not found.");
    public static readonly Error ModelAlreadyExists = Error.Conflict("Catalog.ModelAlreadyExists", "Model with this name already exists for this brand.");

    public static readonly Error GenerationNotFound = Error.NotFound("Catalog.GenerationNotFound", "Generation was not found.");
    public static readonly Error GenerationAlreadyExists = Error.Conflict("Catalog.GenerationAlreadyExists", "Generation with this name already exists for this model.");

    public static readonly Error RegionNotFound = Error.NotFound("Catalog.RegionNotFound", "Region was not found.");
    public static readonly Error RegionAlreadyExists = Error.Conflict("Catalog.RegionAlreadyExists", "Region with this name already exists.");

    public static readonly Error CityNotFound = Error.NotFound("Catalog.CityNotFound", "City was not found.");
    public static readonly Error CityAlreadyExists = Error.Conflict("Catalog.CityAlreadyExists", "City with this name already exists in this region.");
}
