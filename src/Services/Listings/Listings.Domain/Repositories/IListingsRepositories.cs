using BuildingBlocks.Domain;
using Listings.Domain.Entities;
using Listings.Domain.Enums;

namespace Listings.Domain.Repositories;

public sealed record CarSearchCriteria
{
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public double? MinEngineVolume { get; init; }
    public double? MaxEngineVolume { get; init; }
    public int? MinEnginePower { get; init; }
    public int? MaxEnginePower { get; init; }
    public int? MinMileage { get; init; }
    public int? MaxMileage { get; init; }
    public int? MinYear { get; init; }
    public int? MaxYear { get; init; }
    public string? TransmissionType { get; init; }
    public string? BodyType { get; init; }
    public string? EngineType { get; init; }
    public string? DriveTrain { get; init; }
    public string? Color { get; init; }
    public string? InteriorColor { get; init; }
    public string? InteriorMaterial { get; init; }
    public string? CarState { get; init; }
    public string? RegistrationCountry { get; init; }
    public string? SearchText { get; init; }
    public Guid? BrandId { get; init; }
    public Guid? ModelId { get; init; }
    public Guid? GenerationId { get; init; }
    public Guid? RegionId { get; init; }
    public Guid? CityId { get; init; }
    public bool? TowBar { get; init; }
    public bool? RoofRails { get; init; }
    public bool? SunRoof { get; init; }
    public bool? PanoramicRoof { get; init; }
    public bool? RainSensor { get; init; }
    public bool? RearViewCamera { get; init; }
    public bool? ParkingSensors { get; init; }
    public bool? BlindSpotSensor { get; init; }
    public bool? HeatedSeats { get; init; }
    public bool? HeatedWindshield { get; init; }
    public bool? HeatedMirrors { get; init; }
    public bool? HeatedSteeringWheel { get; init; }
    public bool? AutonomousHeater { get; init; }
    public bool? ClimateControl { get; init; }
    public bool? AirConditioner { get; init; }
    public bool? CruiseControl { get; init; }
    public bool? SteeringWheelMultimedia { get; init; }
    public bool? ElectricSeats { get; init; }
    public bool? FrontElectroWindows { get; init; }
    public bool? RearElectroWindows { get; init; }
    public bool? AirBags { get; init; }
    public bool? IsTradable { get; init; }
    public bool? IsRegistered { get; init; }
    public bool? Abs { get; init; }
    public bool? Esp { get; init; }
    public bool? Asr { get; init; }
    public bool? Immobilizer { get; init; }
    public bool? Signaling { get; init; }
    public CarSortBy SortBy { get; init; } = CarSortBy.Newest;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public interface ICarRepository
{
    Task<Car?> GetByIdAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default);
    Task<Car?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Car> Items, int TotalCount)> GetBySellerIdAsync(Guid sellerId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<int> CountActiveAsync(CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Car> Items, int TotalCount)> SearchAsync(CarSearchCriteria criteria, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Car> Items, int TotalCount)> GetAllForAdminAsync(CarStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task IncrementViewsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TResult> ExecuteWithCarLockAsync<TResult>(
        Guid carId,
        Func<Car?, CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken = default) where TResult : Result;
    Task AddAsync(Car car, CancellationToken cancellationToken = default);
    void Remove(Car car);
}

public interface IFavouriteRepository
{
    Task<bool> ExistsAsync(Guid userId, Guid carId, CancellationToken cancellationToken = default);
    Task<UserFavouriteCar?> GetAsync(Guid userId, Guid carId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Car> Items, int TotalCount)> GetUserFavouritesAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetUserFavouriteIdsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(UserFavouriteCar favourite, CancellationToken cancellationToken = default);
    void Remove(UserFavouriteCar favourite);
}

public interface IReferenceReplicaRepository
{
    Task<GenerationReplica?> GetGenerationAsync(Guid generationId, CancellationToken cancellationToken = default);
    Task<CityReplica?> GetCityAsync(Guid cityId, CancellationToken cancellationToken = default);
    Task EnsureSellerExistsAsync(Guid sellerId, string name, string surname, string phoneNumber, CancellationToken cancellationToken = default);
}
