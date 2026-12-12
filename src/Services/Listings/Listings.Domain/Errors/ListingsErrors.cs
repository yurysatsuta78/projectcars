using BuildingBlocks.Domain;

namespace Listings.Domain.Errors;

public static class ListingsErrors
{
    public static readonly Error CarNotFound = Error.NotFound("Listings.CarNotFound", "Car listing was not found.");
    public static readonly Error Forbidden = Error.Forbidden("Listings.Forbidden", "You do not have permission to modify this listing.");
    public static readonly Error GenerationNotFound = Error.NotFound("Listings.GenerationNotFound", "Selected generation does not exist.");
    public static readonly Error CityNotFound = Error.NotFound("Listings.CityNotFound", "Selected city does not exist.");
    public static readonly Error ProdYearOutOfRange = Error.Validation("Listings.ProdYearOutOfRange", "Production year does not match the selected generation's production years.");
    public static readonly Error TooManyImages = Error.Validation("Listings.TooManyImages", "A listing can have at most 10 images.");
    public static readonly Error ImageNotFound = Error.NotFound("Listings.ImageNotFound", "Image was not found on this listing.");
    public static readonly Error AlreadyInFavourites = Error.Conflict("Listings.AlreadyInFavourites", "Car is already in favourites.");
    public static readonly Error NotInFavourites = Error.NotFound("Listings.NotInFavourites", "Car was not found in favourites.");
}
