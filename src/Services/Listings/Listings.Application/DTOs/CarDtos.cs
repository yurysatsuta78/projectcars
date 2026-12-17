using BuildingBlocks.Application.Storage;
using Listings.Domain.Entities;
using Listings.Domain.Enums;
using Listings.Domain.ValueObjects;

namespace Listings.Application.DTOs;

public sealed record CarImageDto(Guid Id, string ImageUrl, int SortOrder, bool IsMain);

public sealed record CarDto(
    Guid Id,
    decimal Price,
    double EngineVolume,
    string TransmissionType,
    string BodyType,
    string EngineType,
    string DriveTrain,
    int EnginePower,
    int Mileage,
    int ProdYear,
    string Color,
    string InteriorColor,
    string InteriorMaterial,
    string Description,
    string CarState,
    string RegistrationCountry,
    CarOptions Options,
    CarStatus Status,
    int ViewsCount,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    Guid GenerationId,
    string? GenerationName,
    string? ModelName,
    string? BrandName,
    Guid CityId,
    string? CityName,
    Guid? RegionId,
    string? RegionName,
    Guid SellerId,
    string? SellerName,
    string? SellerPhone,
    IReadOnlyList<CarImageDto> Images);

public static class CarMapper
{
    public static CarDto ToDto(Car car, IFileUrlResolver? urlResolver = null) =>
        new(
            car.Id,
            car.Price,
            car.EngineVolume,
            car.TransmissionType,
            car.BodyType,
            car.EngineType,
            car.DriveTrain,
            car.EnginePower,
            car.Mileage,
            car.ProdYear,
            car.Color,
            car.InteriorColor,
            car.InteriorMaterial,
            car.Description,
            car.CarState,
            car.RegistrationCountry,
            car.Options,
            car.Status,
            car.ViewsCount,
            car.CreatedAtUtc,
            car.UpdatedAtUtc,
            car.GenerationId,
            car.Generation?.GenerationName,
            car.Generation?.ModelName,
            car.Generation?.BrandName,
            car.CityId,
            car.City?.CityName,
            car.City?.RegionId,
            car.City?.RegionName,
            car.SellerId,
            car.Seller is null ? null : $"{car.Seller.Name} {car.Seller.Surname}".Trim(),
            car.Seller?.PhoneNumber,
            car.Images
                .OrderBy(i => i.SortOrder)
                .Select(i => new CarImageDto(
                    i.Id,
                    urlResolver?.Resolve(i.ImageUrl) ?? i.ImageUrl,
                    i.SortOrder,
                    i.IsMain))
                .ToArray());
}
