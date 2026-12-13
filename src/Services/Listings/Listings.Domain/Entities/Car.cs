using BuildingBlocks.Domain;
using Listings.Domain.Enums;
using Listings.Domain.ValueObjects;

namespace Listings.Domain.Entities;

public sealed class Car : Entity
{
    private readonly List<CarImage> _images = [];

    private Car()
    {
    }

    private Car(
        Guid id,
        decimal price,
        double engineVolume,
        string transmissionType,
        string bodyType,
        string engineType,
        string driveTrain,
        int enginePower,
        int mileage,
        int prodYear,
        string color,
        string interiorColor,
        string interiorMaterial,
        string description,
        string carState,
        string registrationCountry,
        CarOptions options,
        Guid generationId,
        Guid cityId,
        Guid sellerId)
        : base(id)
    {
        Price = price;
        EngineVolume = engineVolume;
        TransmissionType = transmissionType;
        BodyType = bodyType;
        EngineType = engineType;
        DriveTrain = driveTrain;
        EnginePower = enginePower;
        Mileage = mileage;
        ProdYear = prodYear;
        Color = color;
        InteriorColor = interiorColor;
        InteriorMaterial = interiorMaterial;
        Description = description;
        CarState = carState;
        RegistrationCountry = registrationCountry;
        Options = options;
        GenerationId = generationId;
        CityId = cityId;
        SellerId = sellerId;
        Status = CarStatus.Active;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public decimal Price { get; private set; }
    public double EngineVolume { get; private set; }
    public string TransmissionType { get; private set; } = string.Empty;
    public string BodyType { get; private set; } = string.Empty;
    public string EngineType { get; private set; } = string.Empty;
    public string DriveTrain { get; private set; } = string.Empty;
    public int EnginePower { get; private set; }
    public int Mileage { get; private set; }
    public int ProdYear { get; private set; }
    public string Color { get; private set; } = string.Empty;
    public string InteriorColor { get; private set; } = string.Empty;
    public string InteriorMaterial { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string CarState { get; private set; } = string.Empty;
    public string RegistrationCountry { get; private set; } = string.Empty;
    public CarOptions Options { get; private set; } = new();
    public CarStatus Status { get; private set; }
    public int ViewsCount { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }

    public Guid GenerationId { get; private set; }
    public Guid CityId { get; private set; }
    public Guid SellerId { get; private set; }

    public GenerationReplica? Generation { get; private set; }
    public CityReplica? City { get; private set; }
    public SellerReplica? Seller { get; private set; }
    public IReadOnlyCollection<CarImage> Images => _images.AsReadOnly();

    public static Car Create(
        decimal price,
        double engineVolume,
        string transmissionType,
        string bodyType,
        string engineType,
        string driveTrain,
        int enginePower,
        int mileage,
        int prodYear,
        string color,
        string interiorColor,
        string interiorMaterial,
        string description,
        string carState,
        string registrationCountry,
        CarOptions options,
        Guid generationId,
        Guid cityId,
        Guid sellerId) =>
        new(
            Guid.NewGuid(),
            price,
            engineVolume,
            transmissionType.Trim(),
            bodyType.Trim(),
            engineType.Trim(),
            driveTrain.Trim(),
            enginePower,
            mileage,
            prodYear,
            color.Trim(),
            interiorColor.Trim(),
            interiorMaterial.Trim(),
            description.Trim(),
            carState.Trim(),
            registrationCountry.Trim(),
            options,
            generationId,
            cityId,
            sellerId);

    public void Update(
        decimal price,
        double engineVolume,
        string transmissionType,
        string bodyType,
        string engineType,
        string driveTrain,
        int enginePower,
        int mileage,
        int prodYear,
        string color,
        string interiorColor,
        string interiorMaterial,
        string description,
        string carState,
        string registrationCountry,
        CarOptions options,
        Guid cityId)
    {
        Price = price;
        EngineVolume = engineVolume;
        TransmissionType = transmissionType.Trim();
        BodyType = bodyType.Trim();
        EngineType = engineType.Trim();
        DriveTrain = driveTrain.Trim();
        EnginePower = enginePower;
        Mileage = mileage;
        ProdYear = prodYear;
        Color = color.Trim();
        InteriorColor = interiorColor.Trim();
        InteriorMaterial = interiorMaterial.Trim();
        Description = description.Trim();
        CarState = carState.Trim();
        RegistrationCountry = registrationCountry.Trim();
        Options = options;
        CityId = cityId;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public Result Hide()
    {
        if (Status == CarStatus.Hidden)
        {
            return Error.Conflict("Car.AlreadyHidden", "Listing is already hidden.");
        }

        Status = CarStatus.Hidden;
        UpdatedAtUtc = DateTime.UtcNow;
        return Result.Success();
    }

    public Result Unhide()
    {
        if (Status == CarStatus.Active)
        {
            return Error.Conflict("Car.AlreadyActive", "Listing is already active.");
        }

        Status = CarStatus.Active;
        UpdatedAtUtc = DateTime.UtcNow;
        return Result.Success();
    }

    public Result MarkAsSold()
    {
        if (Status == CarStatus.Sold)
        {
            return Error.Conflict("Car.AlreadySold", "Listing is already marked as sold.");
        }

        Status = CarStatus.Sold;
        UpdatedAtUtc = DateTime.UtcNow;
        return Result.Success();
    }

    public void IncrementViews() => ViewsCount++;

    public CarImage AddImage(string imageUrl, bool isMain = false)
    {
        var sortOrder = _images.Count == 0 ? 0 : _images.Max(i => i.SortOrder) + 1;
        var shouldBeMain = isMain || _images.Count == 0;
        if (shouldBeMain)
        {
            foreach (var img in _images)
            {
                img.SetMain(false);
            }
        }

        var image = CarImage.Create(Id, imageUrl, sortOrder, shouldBeMain);
        _images.Add(image);
        return image;
    }

    public CarImage? RemoveImage(Guid imageId)
    {
        var image = _images.FirstOrDefault(i => i.Id == imageId);
        if (image is null)
        {
            return null;
        }

        _images.Remove(image);

        var ordered = _images.OrderBy(i => i.SortOrder).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].SetSortOrder(i);
        }

        if (image.IsMain && ordered.Count > 0)
        {
            ordered[0].SetMain(true);
        }

        return image;
    }

    public Result SetMainImage(Guid imageId)
    {
        var target = _images.FirstOrDefault(i => i.Id == imageId);
        if (target is null)
        {
            return Error.NotFound("Listings.ImageNotFound", "Image was not found on this listing.");
        }

        foreach (var img in _images)
        {
            img.SetMain(img.Id == imageId);
        }

        UpdatedAtUtc = DateTime.UtcNow;
        return Result.Success();
    }
}

public sealed class CarImage : Entity
{
    private CarImage()
    {
    }

    private CarImage(Guid id, Guid carId, string imageUrl, int sortOrder, bool isMain)
        : base(id)
    {
        CarId = carId;
        ImageUrl = imageUrl;
        SortOrder = sortOrder;
        IsMain = isMain;
    }

    public Guid CarId { get; private set; }
    public string ImageUrl { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }
    public bool IsMain { get; private set; }

    public static CarImage Create(Guid carId, string imageUrl, int sortOrder, bool isMain) =>
        new(Guid.NewGuid(), carId, imageUrl, sortOrder, isMain);

    public void SetMain(bool isMain) => IsMain = isMain;
    public void SetSortOrder(int sortOrder) => SortOrder = sortOrder;
}

public sealed class UserFavouriteCar
{
    private UserFavouriteCar()
    {
    }

    public UserFavouriteCar(Guid userId, Guid carId)
    {
        UserId = userId;
        CarId = carId;
        AddedAtUtc = DateTime.UtcNow;
    }

    public Guid UserId { get; private set; }
    public Guid CarId { get; private set; }
    public DateTime AddedAtUtc { get; private set; }
    public Car? Car { get; private set; }
}
