using BuildingBlocks.Domain;

namespace Catalog.Domain.Entities;

public sealed class Brand : Entity
{
    private readonly List<Model> _models = [];

    private Brand()
    {
    }

    private Brand(Guid id, string name, string? imageUrl)
        : base(id)
    {
        Name = name;
        ImageUrl = imageUrl;
    }

    public string Name { get; private set; } = string.Empty;
    public string? ImageUrl { get; private set; }
    public IReadOnlyCollection<Model> Models => _models.AsReadOnly();

    public static Brand Create(string name, string? imageUrl) =>
        new(Guid.NewGuid(), name.Trim(), imageUrl);

    public void Update(string name, string? imageUrl = null)
    {
        Name = name.Trim();
        if (imageUrl is not null)
        {
            ImageUrl = imageUrl;
        }
    }
}

public sealed class Model : Entity
{
    private readonly List<Generation> _generations = [];

    private Model()
    {
    }

    private Model(Guid id, string name, Guid brandId)
        : base(id)
    {
        Name = name;
        BrandId = brandId;
    }

    public string Name { get; private set; } = string.Empty;
    public Guid BrandId { get; private set; }
    public Brand? Brand { get; private set; }
    public IReadOnlyCollection<Generation> Generations => _generations.AsReadOnly();

    public static Model Create(string name, Guid brandId) =>
        new(Guid.NewGuid(), name.Trim(), brandId);

    public void Update(string name) => Name = name.Trim();
}

public sealed class Generation : Entity
{
    private Generation()
    {
    }

    private Generation(
        Guid id,
        string name,
        bool restyling,
        int startYear,
        int endYear,
        Guid modelId,
        string? imageUrl)
        : base(id)
    {
        Name = name;
        Restyling = restyling;
        StartYear = startYear;
        EndYear = endYear;
        ModelId = modelId;
        ImageUrl = imageUrl;
    }

    public string Name { get; private set; } = string.Empty;
    public bool Restyling { get; private set; }
    public int StartYear { get; private set; }
    public int EndYear { get; private set; }
    public Guid ModelId { get; private set; }
    public Model? Model { get; private set; }
    public string? ImageUrl { get; private set; }

    public static Generation Create(
        string name,
        bool restyling,
        int startYear,
        int endYear,
        Guid modelId,
        string? imageUrl) =>
        new(Guid.NewGuid(), name.Trim(), restyling, startYear, endYear, modelId, imageUrl);

    public void Update(string name, bool restyling, int startYear, int endYear, string? imageUrl = null)
    {
        Name = name.Trim();
        Restyling = restyling;
        StartYear = startYear;
        EndYear = endYear;
        if (imageUrl is not null)
        {
            ImageUrl = imageUrl;
        }
    }
}
