namespace Listings.Domain.Entities;

public sealed class GenerationReplica
{
    private GenerationReplica()
    {
    }

    public GenerationReplica(
        Guid id,
        Guid modelId,
        Guid brandId,
        string generationName,
        string modelName,
        string brandName,
        int startYear,
        int endYear)
    {
        Id = id;
        ModelId = modelId;
        BrandId = brandId;
        GenerationName = generationName;
        ModelName = modelName;
        BrandName = brandName;
        StartYear = startYear;
        EndYear = endYear;
    }

    public Guid Id { get; private set; }
    public Guid ModelId { get; private set; }
    public Guid BrandId { get; private set; }
    public string GenerationName { get; private set; } = string.Empty;
    public string ModelName { get; private set; } = string.Empty;
    public string BrandName { get; private set; } = string.Empty;
    public int StartYear { get; private set; }
    public int EndYear { get; private set; }
    public bool IsDeleted { get; private set; }

    public void Update(
        Guid modelId,
        Guid brandId,
        string generationName,
        string modelName,
        string brandName,
        int startYear,
        int endYear)
    {
        ModelId = modelId;
        BrandId = brandId;
        GenerationName = generationName;
        ModelName = modelName;
        BrandName = brandName;
        StartYear = startYear;
        EndYear = endYear;
        IsDeleted = false;
    }

    public void UpdateBrandName(string brandName) => BrandName = brandName;
    public void UpdateModelName(string modelName) => ModelName = modelName;
    public void MarkDeleted() => IsDeleted = true;
}

public sealed class CityReplica
{
    private CityReplica()
    {
    }

    public CityReplica(Guid id, Guid regionId, string cityName, string regionName)
    {
        Id = id;
        RegionId = regionId;
        CityName = cityName;
        RegionName = regionName;
    }

    public Guid Id { get; private set; }
    public Guid RegionId { get; private set; }
    public string CityName { get; private set; } = string.Empty;
    public string RegionName { get; private set; } = string.Empty;
    public bool IsDeleted { get; private set; }

    public void Update(Guid regionId, string cityName, string regionName)
    {
        RegionId = regionId;
        CityName = cityName;
        RegionName = regionName;
        IsDeleted = false;
    }

    public void UpdateRegionName(string regionName) => RegionName = regionName;
    public void MarkDeleted() => IsDeleted = true;
}

public sealed class SellerReplica
{
    private SellerReplica()
    {
    }

    public SellerReplica(Guid id, string name, string surname, string phoneNumber, DateTime? updatedAtUtc = null)
    {
        Id = id;
        Name = name;
        Surname = surname;
        PhoneNumber = phoneNumber;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Surname { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public DateTime? UpdatedAtUtc { get; private set; }

    public bool Update(string name, string surname, string phoneNumber, DateTime? occurredAtUtc = null)
    {
        if (occurredAtUtc.HasValue && UpdatedAtUtc.HasValue && occurredAtUtc.Value < UpdatedAtUtc.Value)
        {
            return false;
        }

        Name = name;
        Surname = surname;
        PhoneNumber = phoneNumber;
        if (occurredAtUtc.HasValue)
        {
            UpdatedAtUtc = occurredAtUtc.Value;
        }

        return true;
    }
}
