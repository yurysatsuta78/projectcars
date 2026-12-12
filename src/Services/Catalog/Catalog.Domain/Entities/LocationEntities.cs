using BuildingBlocks.Domain;

namespace Catalog.Domain.Entities;

public sealed class Region : Entity
{
    private readonly List<City> _cities = [];

    private Region()
    {
    }

    private Region(Guid id, string name)
        : base(id)
    {
        Name = name;
    }

    public string Name { get; private set; } = string.Empty;
    public IReadOnlyCollection<City> Cities => _cities.AsReadOnly();

    public static Region Create(string name) => new(Guid.NewGuid(), name.Trim());

    public void Update(string name) => Name = name.Trim();
}

public sealed class City : Entity
{
    private City()
    {
    }

    private City(Guid id, string name, Guid regionId)
        : base(id)
    {
        Name = name;
        RegionId = regionId;
    }

    public string Name { get; private set; } = string.Empty;
    public Guid RegionId { get; private set; }
    public Region? Region { get; private set; }

    public static City Create(string name, Guid regionId) => new(Guid.NewGuid(), name.Trim(), regionId);

    public void Update(string name, Guid regionId)
    {
        Name = name.Trim();
        RegionId = regionId;
    }
}
