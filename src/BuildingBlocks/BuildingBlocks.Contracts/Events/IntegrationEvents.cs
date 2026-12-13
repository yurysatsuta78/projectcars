namespace BuildingBlocks.Contracts.Events;

public sealed record UserRegisteredEvent(
    Guid UserId,
    string Name,
    string Surname,
    string PhoneNumber);

public sealed record UserProfileUpdatedEvent(
    Guid UserId,
    string Name,
    string Surname,
    string PhoneNumber,
    DateTime OccurredAtUtc);

public sealed record BrandUpsertedEvent(
    Guid BrandId,
    string Name,
    string? ImageUrl);

public sealed record BrandDeletedEvent(Guid BrandId);

public sealed record ModelUpsertedEvent(
    Guid ModelId,
    Guid BrandId,
    string Name);

public sealed record ModelDeletedEvent(Guid ModelId);

public sealed record GenerationUpsertedEvent(
    Guid GenerationId,
    Guid ModelId,
    Guid BrandId,
    string GenerationName,
    string ModelName,
    string BrandName,
    bool Restyling,
    int StartYear,
    int EndYear,
    string? ImageUrl);

public sealed record GenerationDeletedEvent(Guid GenerationId);

public sealed record RegionUpsertedEvent(
    Guid RegionId,
    string Name);

public sealed record RegionDeletedEvent(Guid RegionId);

public sealed record CityUpsertedEvent(
    Guid CityId,
    Guid RegionId,
    string CityName,
    string RegionName);

public sealed record CityDeletedEvent(Guid CityId);
