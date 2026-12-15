using BuildingBlocks.Domain;
using Listings.Domain.Entities;
using Listings.Domain.Enums;
using Listings.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Listings.Infrastructure.Persistence.Repositories;

public sealed class CarRepository(ListingsDbContext dbContext) : ICarRepository
{
    public Task<Car?> GetByIdAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        IQueryable<Car> query = dbContext.Cars;
        if (includeDetails)
        {
            query = query
                .Include(c => c.Images)
                .Include(c => c.Generation)
                .Include(c => c.City)
                .Include(c => c.Seller)
                .AsSplitQuery();
        }

        return query.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public Task<Car?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Cars
            .AsNoTracking()
            .Include(c => c.Images)
            .Include(c => c.Generation)
            .Include(c => c.City)
            .Include(c => c.Seller)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Car> Items, int TotalCount)> GetBySellerIdAsync(
        Guid sellerId,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Cars
            .AsNoTracking()
            .Where(c => c.SellerId == sellerId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Include(c => c.Images)
            .Include(c => c.Generation)
            .Include(c => c.City)
            .Include(c => c.Seller)
            .AsSplitQuery()
            .OrderByDescending(c => c.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<int> CountActiveAsync(CancellationToken cancellationToken = default) =>
        dbContext.Cars.CountAsync(c => c.Status == CarStatus.Active, cancellationToken);

    public async Task<(IReadOnlyList<Car> Items, int TotalCount)> SearchAsync(
        CarSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Cars
            .AsNoTracking()
            .Where(c => c.Status == CarStatus.Active);

        if (criteria.MinPrice.HasValue) query = query.Where(c => c.Price >= criteria.MinPrice.Value);
        if (criteria.MaxPrice.HasValue) query = query.Where(c => c.Price <= criteria.MaxPrice.Value);
        if (criteria.MinEngineVolume.HasValue) query = query.Where(c => c.EngineVolume >= criteria.MinEngineVolume.Value);
        if (criteria.MaxEngineVolume.HasValue) query = query.Where(c => c.EngineVolume <= criteria.MaxEngineVolume.Value);
        if (criteria.MinEnginePower.HasValue) query = query.Where(c => c.EnginePower >= criteria.MinEnginePower.Value);
        if (criteria.MaxEnginePower.HasValue) query = query.Where(c => c.EnginePower <= criteria.MaxEnginePower.Value);
        if (criteria.MinMileage.HasValue) query = query.Where(c => c.Mileage >= criteria.MinMileage.Value);
        if (criteria.MaxMileage.HasValue) query = query.Where(c => c.Mileage <= criteria.MaxMileage.Value);
        if (criteria.MinYear.HasValue) query = query.Where(c => c.ProdYear >= criteria.MinYear.Value);
        if (criteria.MaxYear.HasValue) query = query.Where(c => c.ProdYear <= criteria.MaxYear.Value);

        if (!string.IsNullOrWhiteSpace(criteria.TransmissionType)) { var v = criteria.TransmissionType.Trim().ToLower(); query = query.Where(c => c.TransmissionType.ToLower() == v); }
        if (!string.IsNullOrWhiteSpace(criteria.BodyType)) { var v = criteria.BodyType.Trim().ToLower(); query = query.Where(c => c.BodyType.ToLower() == v); }
        if (!string.IsNullOrWhiteSpace(criteria.EngineType)) { var v = criteria.EngineType.Trim().ToLower(); query = query.Where(c => c.EngineType.ToLower() == v); }
        if (!string.IsNullOrWhiteSpace(criteria.DriveTrain)) { var v = criteria.DriveTrain.Trim().ToLower(); query = query.Where(c => c.DriveTrain.ToLower() == v); }
        if (!string.IsNullOrWhiteSpace(criteria.Color)) { var v = criteria.Color.Trim().ToLower(); query = query.Where(c => c.Color.ToLower() == v); }
        if (!string.IsNullOrWhiteSpace(criteria.InteriorColor)) { var v = criteria.InteriorColor.Trim().ToLower(); query = query.Where(c => c.InteriorColor.ToLower() == v); }
        if (!string.IsNullOrWhiteSpace(criteria.InteriorMaterial)) { var v = criteria.InteriorMaterial.Trim().ToLower(); query = query.Where(c => c.InteriorMaterial.ToLower() == v); }
        if (!string.IsNullOrWhiteSpace(criteria.CarState)) { var v = criteria.CarState.Trim().ToLower(); query = query.Where(c => c.CarState.ToLower() == v); }
        if (!string.IsNullOrWhiteSpace(criteria.RegistrationCountry)) { var v = criteria.RegistrationCountry.Trim().ToLower(); query = query.Where(c => c.RegistrationCountry.ToLower() == v); }
        if (!string.IsNullOrWhiteSpace(criteria.SearchText))
        {
            var escaped = criteria.SearchText.Trim()
                .Replace(@"\", @"\\")
                .Replace("%", @"\%")
                .Replace("_", @"\_");
            query = query.Where(c => EF.Functions.ILike(c.Description, $"%{escaped}%", @"\"));
        }

        if (criteria.GenerationId.HasValue) query = query.Where(c => c.GenerationId == criteria.GenerationId.Value);
        if (criteria.ModelId.HasValue) query = query.Where(c => c.Generation != null && c.Generation.ModelId == criteria.ModelId.Value);
        if (criteria.BrandId.HasValue) query = query.Where(c => c.Generation != null && c.Generation.BrandId == criteria.BrandId.Value);
        if (criteria.CityId.HasValue) query = query.Where(c => c.CityId == criteria.CityId.Value);
        if (criteria.RegionId.HasValue) query = query.Where(c => c.City != null && c.City.RegionId == criteria.RegionId.Value);

        if (criteria.TowBar == true) query = query.Where(c => c.Options.TowBar);
        if (criteria.RoofRails == true) query = query.Where(c => c.Options.RoofRails);
        if (criteria.SunRoof == true) query = query.Where(c => c.Options.SunRoof);
        if (criteria.PanoramicRoof == true) query = query.Where(c => c.Options.PanoramicRoof);
        if (criteria.RainSensor == true) query = query.Where(c => c.Options.RainSensor);
        if (criteria.RearViewCamera == true) query = query.Where(c => c.Options.RearViewCamera);
        if (criteria.ParkingSensors == true) query = query.Where(c => c.Options.ParkingSensors);
        if (criteria.BlindSpotSensor == true) query = query.Where(c => c.Options.BlindSpotSensor);
        if (criteria.HeatedSeats == true) query = query.Where(c => c.Options.HeatedSeats);
        if (criteria.HeatedWindshield == true) query = query.Where(c => c.Options.HeatedWindshield);
        if (criteria.HeatedMirrors == true) query = query.Where(c => c.Options.HeatedMirrors);
        if (criteria.HeatedSteeringWheel == true) query = query.Where(c => c.Options.HeatedSteeringWheel);
        if (criteria.AutonomousHeater == true) query = query.Where(c => c.Options.AutonomousHeater);
        if (criteria.ClimateControl == true) query = query.Where(c => c.Options.ClimateControl);
        if (criteria.AirConditioner == true) query = query.Where(c => c.Options.AirConditioner);
        if (criteria.CruiseControl == true) query = query.Where(c => c.Options.CruiseControl);
        if (criteria.SteeringWheelMultimedia == true) query = query.Where(c => c.Options.SteeringWheelMultimedia);
        if (criteria.ElectricSeats == true) query = query.Where(c => c.Options.ElectricSeats);
        if (criteria.FrontElectroWindows == true) query = query.Where(c => c.Options.FrontElectroWindows);
        if (criteria.RearElectroWindows == true) query = query.Where(c => c.Options.RearElectroWindows);
        if (criteria.AirBags == true) query = query.Where(c => c.Options.AirBags);
        if (criteria.IsTradable == true) query = query.Where(c => c.Options.IsTradable);
        if (criteria.IsRegistered == true) query = query.Where(c => c.Options.IsRegistered);
        if (criteria.Abs == true) query = query.Where(c => c.Options.Abs);
        if (criteria.Esp == true) query = query.Where(c => c.Options.Esp);
        if (criteria.Asr == true) query = query.Where(c => c.Options.Asr);
        if (criteria.Immobilizer == true) query = query.Where(c => c.Options.Immobilizer);
        if (criteria.Signaling == true) query = query.Where(c => c.Options.Signaling);

        var totalCount = await query.CountAsync(cancellationToken);

        query = criteria.SortBy switch
        {
            CarSortBy.PriceAsc => query.OrderBy(c => c.Price).ThenByDescending(c => c.CreatedAtUtc),
            CarSortBy.PriceDesc => query.OrderByDescending(c => c.Price).ThenByDescending(c => c.CreatedAtUtc),
            CarSortBy.YearDesc => query.OrderByDescending(c => c.ProdYear).ThenByDescending(c => c.CreatedAtUtc),
            CarSortBy.MileageAsc => query.OrderBy(c => c.Mileage).ThenByDescending(c => c.CreatedAtUtc),
            _ => query.OrderByDescending(c => c.CreatedAtUtc)
        };

        var items = await query
            .Include(c => c.Images)
            .Include(c => c.Generation)
            .Include(c => c.City)
            .Include(c => c.Seller)
            .AsSplitQuery()
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<Car> Items, int TotalCount)> GetAllForAdminAsync(
        CarStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Cars.AsNoTracking();
        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Include(c => c.Images)
            .Include(c => c.Generation)
            .Include(c => c.City)
            .Include(c => c.Seller)
            .AsSplitQuery()
            .OrderByDescending(c => c.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task IncrementViewsAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Cars
            .Where(c => c.Id == id)
            .ExecuteUpdateAsync(
                s => s.SetProperty(c => c.ViewsCount, c => c.ViewsCount + 1),
                cancellationToken);

    public async Task<TResult> ExecuteWithCarLockAsync<TResult>(
        Guid carId,
        Func<Car?, CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken = default) where TResult : Result
    {
        await using var tx = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM cars WHERE \"Id\" = {carId} FOR UPDATE",
            cancellationToken);

        dbContext.ChangeTracker.Clear();

        var car = await dbContext.Cars
            .Include(c => c.Images)
            .FirstOrDefaultAsync(c => c.Id == carId, cancellationToken);

        var result = await action(car, cancellationToken);
        if (result.IsSuccess)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        else
        {
            await tx.RollbackAsync(cancellationToken);
        }

        return result;
    }

    public async Task AddAsync(Car car, CancellationToken cancellationToken = default) =>
        await dbContext.Cars.AddAsync(car, cancellationToken);

    public void Remove(Car car) => dbContext.Cars.Remove(car);
}

public sealed class FavouriteRepository(ListingsDbContext dbContext) : IFavouriteRepository
{
    public Task<bool> ExistsAsync(Guid userId, Guid carId, CancellationToken cancellationToken = default) =>
        dbContext.FavouriteCars.AnyAsync(f => f.UserId == userId && f.CarId == carId, cancellationToken);

    public Task<UserFavouriteCar?> GetAsync(Guid userId, Guid carId, CancellationToken cancellationToken = default) =>
        dbContext.FavouriteCars.FirstOrDefaultAsync(f => f.UserId == userId && f.CarId == carId, cancellationToken);

    public async Task<(IReadOnlyList<Car> Items, int TotalCount)> GetUserFavouritesAsync(
        Guid userId,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.FavouriteCars
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.Car != null && f.Car.Status == CarStatus.Active);

        var totalCount = await query.CountAsync(cancellationToken);

        var favourites = await query
            .Include(f => f.Car!)
                .ThenInclude(c => c.Images)
            .Include(f => f.Car!)
                .ThenInclude(c => c.Generation)
            .Include(f => f.Car!)
                .ThenInclude(c => c.City)
            .Include(f => f.Car!)
                .ThenInclude(c => c.Seller)
            .AsSplitQuery()
            .OrderByDescending(f => f.AddedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (favourites.Select(f => f.Car!).ToList(), totalCount);
    }

    public async Task<IReadOnlyList<Guid>> GetUserFavouriteIdsAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        await dbContext.FavouriteCars
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.Car != null && f.Car.Status == CarStatus.Active)
            .OrderByDescending(f => f.AddedAtUtc)
            .Select(f => f.CarId)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(UserFavouriteCar favourite, CancellationToken cancellationToken = default) =>
        await dbContext.FavouriteCars.AddAsync(favourite, cancellationToken);

    public void Remove(UserFavouriteCar favourite) => dbContext.FavouriteCars.Remove(favourite);
}

public sealed class ReferenceReplicaRepository(ListingsDbContext dbContext) : IReferenceReplicaRepository
{
    public Task<GenerationReplica?> GetGenerationAsync(Guid generationId, CancellationToken cancellationToken = default) =>
        dbContext.Generations.AsNoTracking().FirstOrDefaultAsync(g => g.Id == generationId && !g.IsDeleted, cancellationToken);

    public Task<CityReplica?> GetCityAsync(Guid cityId, CancellationToken cancellationToken = default) =>
        dbContext.Cities.AsNoTracking().FirstOrDefaultAsync(c => c.Id == cityId && !c.IsDeleted, cancellationToken);

    public async Task EnsureSellerExistsAsync(
        Guid sellerId,
        string name,
        string surname,
        string phoneNumber,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
             INSERT INTO seller_replicas ("Id", "Name", "Surname", "PhoneNumber")
             VALUES ({sellerId}, {name}, {surname}, {phoneNumber})
             ON CONFLICT ("Id") DO NOTHING
             """,
            cancellationToken);
    }
}
