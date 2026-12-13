namespace Catalog.Application.DTOs;

public sealed record BrandDto(Guid Id, string Name, string? ImageUrl);
public sealed record ModelDto(Guid Id, string Name, Guid BrandId);
public sealed record GenerationDto(
    Guid Id,
    string Name,
    bool Restyling,
    int StartYear,
    int EndYear,
    Guid ModelId,
    string? ImageUrl);
public sealed record RegionDto(Guid Id, string Name);
public sealed record CityDto(Guid Id, string Name, Guid RegionId);
