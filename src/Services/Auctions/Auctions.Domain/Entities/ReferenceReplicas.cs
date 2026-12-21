namespace Auctions.Domain.Entities;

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

    public string FullTitle => $"{BrandName} {ModelName} {GenerationName}".Trim();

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

public sealed class UserReplica
{
    private UserReplica()
    {
    }

    public UserReplica(Guid id, string name, string surname, string phoneNumber, DateTime? updatedAtUtc = null)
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
    public DateTime? AuctionBannedUntilUtc { get; private set; }
    public string? BanReason { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }

    public string ShortDisplayName
    {
        get
        {
            var first = string.IsNullOrWhiteSpace(Name) ? "Участник" : Name.Trim();
            var lastInitial = string.IsNullOrWhiteSpace(Surname) ? string.Empty : $" {Surname.Trim()[0]}.";
            return $"{first}{lastInitial}";
        }
    }

    public string FullName => $"{Name} {Surname}".Trim();

    public bool IsAuctionBanned(DateTime nowUtc) =>
        AuctionBannedUntilUtc.HasValue && AuctionBannedUntilUtc.Value > nowUtc;

    public bool UpdateProfile(string name, string surname, string phoneNumber, DateTime? occurredAtUtc = null)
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

    public void SetAuctionBan(DateTime? bannedUntilUtc, string? reason)
    {
        AuctionBannedUntilUtc = bannedUntilUtc;
        BanReason = bannedUntilUtc.HasValue ? reason?.Trim() : null;
    }
}
