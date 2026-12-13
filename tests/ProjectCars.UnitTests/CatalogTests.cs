using System.Reflection;
using BuildingBlocks.Application.Caching;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using Catalog.Application.Abstractions;
using Catalog.Application.Features.Brands;
using Catalog.Application.Features.Generations;
using Catalog.Application.Features.Locations;
using Catalog.Application.Features.Models;
using Catalog.Domain.Entities;
using Catalog.Domain.Errors;
using Catalog.Domain.Repositories;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace ProjectCars.UnitTests;

public sealed class CatalogTests
{
    [Fact]
    public void CreateBrandValidator_RejectsNonImageContentTypeAndOversizedFile()
    {
        var validator = new CreateBrandCommandValidator();

        using var pdf = new FileUpload(new MemoryStream([1, 2, 3]), "doc.pdf", "application/pdf", 100);
        var pdfResult = validator.Validate(new CreateBrandCommand("Audi", pdf));
        Assert.False(pdfResult.IsValid);

        using var huge = new FileUpload(new MemoryStream([1]), "logo.png", "image/png", 6 * 1024 * 1024);
        var hugeResult = validator.Validate(new CreateBrandCommand("Audi", huge));
        Assert.False(hugeResult.IsValid);

        using var valid = new FileUpload(new MemoryStream([1, 2, 3]), "logo.png", "image/png", 1024);
        var okResult = validator.Validate(new CreateBrandCommand("Audi", valid));
        Assert.True(okResult.IsValid);
    }

    [Fact]
    public void CreateGenerationValidator_RejectsEndYearBeforeStartYear()
    {
        var validator = new CreateGenerationCommandValidator();
        using var img = new FileUpload(new MemoryStream([1, 2]), "gen.jpg", "image/jpeg", 512);

        var invalid = validator.Validate(new CreateGenerationCommand("C7", false, 2018, 2011, Guid.NewGuid(), img));
        Assert.False(invalid.IsValid);

        var valid = validator.Validate(new CreateGenerationCommand("C7", false, 2011, 2018, Guid.NewGuid(), img));
        Assert.True(valid.IsValid);
    }

    [Fact]
    public async Task CreateBrandHandler_ReturnsConflictOnDuplicate_AndResolvesUrlOnSuccess()
    {
        var brandRepo = Substitute.For<IBrandRepository>();
        brandRepo.ExistsByNameAsync("Audi", null, Arg.Any<CancellationToken>()).Returns(true);

        var fileStorage = Substitute.For<IFileStorageService>();
        var urlResolver = Substitute.For<IFileUrlResolver>();
        urlResolver.Resolve("brands/bmw.png").Returns("http://cdn/projectcars/brands/bmw.png");

        var cache = Substitute.For<ICacheService>();
        var uow = Substitute.For<IUnitOfWork>();
        var publisher = Substitute.For<ICatalogEventPublisher>();

        var handler = new CreateBrandCommandHandler(brandRepo, fileStorage, urlResolver, cache, uow, publisher);

        using var img1 = new FileUpload(new MemoryStream([1]), "audi.png", "image/png", 100);
        var duplicate = await handler.Handle(new CreateBrandCommand("Audi", img1), default);
        Assert.True(duplicate.IsFailure);
        Assert.Equal(CatalogErrors.BrandAlreadyExists, duplicate.Error);

        fileStorage.UploadImageAsync(Arg.Any<FileUpload>(), "brands", ImageFormat.Png, 75, Arg.Any<CancellationToken>())
            .Returns(Result.Success("brands/bmw.png"));

        using var img2 = new FileUpload(new MemoryStream([1]), "bmw.png", "image/png", 100);
        var created = await handler.Handle(new CreateBrandCommand("BMW", img2), default);
        Assert.True(created.IsSuccess);
        Assert.Equal("http://cdn/projectcars/brands/bmw.png", created.Value.ImageUrl);
        await cache.Received(1).RemoveAsync(CatalogCacheKeys.BrandsAll, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateBrandHandler_CleansUpUploadedFile_WhenSaveChangesThrows()
    {
        var brandRepo = Substitute.For<IBrandRepository>();
        var fileStorage = Substitute.For<IFileStorageService>();
        fileStorage.UploadImageAsync(Arg.Any<FileUpload>(), "brands", ImageFormat.Png, 75, Arg.Any<CancellationToken>())
            .Returns(Result.Success("brands/orphan.png"));

        var uow = Substitute.For<IUnitOfWork>();
        uow.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("DB down"));

        var handler = new CreateBrandCommandHandler(
            brandRepo, fileStorage, Substitute.For<IFileUrlResolver>(),
            Substitute.For<ICacheService>(), uow, Substitute.For<ICatalogEventPublisher>());

        using var img = new FileUpload(new MemoryStream([1]), "logo.png", "image/png", 100);
        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(new CreateBrandCommand("Volvo", img), default));

        await fileStorage.Received(1).DeleteAsync("brands/orphan.png", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteBrandHandler_DeletesBrandAndChildGenerationImages_AndInvalidatesAllCaches()
    {
        var brand = Brand.Create("Audi", "brands/audi.png");
        var model = Model.Create("A6", brand.Id);
        var gen = Generation.Create("C7", false, 2011, 2018, model.Id, "generations/c7.jpg");

        AddPrivateCollectionItem(brand, "_models", model);
        AddPrivateCollectionItem(model, "_generations", gen);

        var brandRepo = Substitute.For<IBrandRepository>();
        brandRepo.GetByIdWithHierarchyAsync(brand.Id, Arg.Any<CancellationToken>()).Returns(brand);

        var fileStorage = Substitute.For<IFileStorageService>();
        var cache = Substitute.For<ICacheService>();
        var callOrder = new List<string>();

        var uow = Substitute.For<IUnitOfWork>();
        uow.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1)
            .AndDoes(_ => callOrder.Add("SaveChanges"));

        var publisher = Substitute.For<ICatalogEventPublisher>();
        publisher.PublishAsync(Arg.Any<BrandDeletedEvent>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask)
            .AndDoes(_ => callOrder.Add("Publish"));

        var handler = new DeleteBrandCommandHandler(brandRepo, fileStorage, cache, uow, publisher);
        var result = await handler.Handle(new DeleteBrandCommand(brand.Id), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(["Publish", "SaveChanges"], callOrder);
        await fileStorage.Received(1).DeleteAsync("brands/audi.png", Arg.Any<CancellationToken>());
        await fileStorage.Received(1).DeleteAsync("generations/c7.jpg", Arg.Any<CancellationToken>());
        await cache.Received(1).RemoveAsync(CatalogCacheKeys.BrandsAll, Arg.Any<CancellationToken>());
        await cache.Received(1).RemoveAsync(CatalogCacheKeys.ModelsByBrand(brand.Id), Arg.Any<CancellationToken>());
        await cache.Received(1).RemoveAsync(CatalogCacheKeys.GenerationsByModel(model.Id), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteModelHandler_DeletesChildGenerationImages_AndInvalidatesCaches()
    {
        var model = Model.Create("A6", Guid.NewGuid());
        var gen1 = Generation.Create("C7", false, 2011, 2018, model.Id, "generations/c7.jpg");
        var gen2 = Generation.Create("C8", false, 2018, 2024, model.Id, "generations/c8.jpg");
        AddPrivateCollectionItem(model, "_generations", gen1);
        AddPrivateCollectionItem(model, "_generations", gen2);

        var modelRepo = Substitute.For<IModelRepository>();
        modelRepo.GetByIdWithGenerationsAsync(model.Id, Arg.Any<CancellationToken>()).Returns(model);

        var fileStorage = Substitute.For<IFileStorageService>();
        var cache = Substitute.For<ICacheService>();
        var handler = new DeleteModelCommandHandler(
            modelRepo, fileStorage, cache, Substitute.For<IUnitOfWork>(), Substitute.For<ICatalogEventPublisher>());

        var result = await handler.Handle(new DeleteModelCommand(model.Id), default);

        Assert.True(result.IsSuccess);
        await fileStorage.Received(1).DeleteAsync("generations/c7.jpg", Arg.Any<CancellationToken>());
        await fileStorage.Received(1).DeleteAsync("generations/c8.jpg", Arg.Any<CancellationToken>());
        await cache.Received(1).RemoveAsync(CatalogCacheKeys.GenerationsByModel(model.Id), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateCityHandler_ReturnsNotFoundForMissingRegion_AndConflictForDuplicate()
    {
        var region = Region.Create("Минская область");
        var regionRepo = Substitute.For<IRegionRepository>();
        regionRepo.GetByIdAsync(region.Id, Arg.Any<CancellationToken>()).Returns(region);

        var cityRepo = Substitute.For<ICityRepository>();
        cityRepo.ExistsByNameAsync(region.Id, "Минск", null, Arg.Any<CancellationToken>()).Returns(true);

        var handler = new CreateCityCommandHandler(
            regionRepo, cityRepo, Substitute.For<ICacheService>(),
            Substitute.For<IUnitOfWork>(), Substitute.For<ICatalogEventPublisher>());

        var missingRegion = await handler.Handle(new CreateCityCommand("Брест", Guid.NewGuid()), default);
        Assert.True(missingRegion.IsFailure);
        Assert.Equal(CatalogErrors.RegionNotFound, missingRegion.Error);

        var duplicateCity = await handler.Handle(new CreateCityCommand("Минск", region.Id), default);
        Assert.True(duplicateCity.IsFailure);
        Assert.Equal(CatalogErrors.CityAlreadyExists, duplicateCity.Error);
    }

    [Fact]
    public async Task GetAllBrandsHandler_ResolvesPublicUrlAfterCacheHit()
    {
        var cachedBrand = new Catalog.Application.DTOs.BrandDto(Guid.NewGuid(), "Audi", "brands/audi.png");
        var cache = Substitute.For<ICacheService>();
        cache.GetAsync<List<Catalog.Application.DTOs.BrandDto>>(CatalogCacheKeys.BrandsAll, Arg.Any<CancellationToken>())
            .Returns([cachedBrand]);

        var urlResolver = Substitute.For<IFileUrlResolver>();
        urlResolver.Resolve("brands/audi.png").Returns("https://cdn-new.example.com/projectcars/brands/audi.png");

        var brandRepo = Substitute.For<IBrandRepository>();
        var handler = new GetAllBrandsQueryHandler(brandRepo, cache, urlResolver);

        var result = await handler.Handle(new GetAllBrandsQuery(), default);

        Assert.True(result.IsSuccess);
        Assert.Equal("https://cdn-new.example.com/projectcars/brands/audi.png", result.Value[0].ImageUrl);
        await brandRepo.DidNotReceive().GetAllAsync(Arg.Any<CancellationToken>());
    }

    private static void AddPrivateCollectionItem<TParent, TItem>(TParent parent, string fieldName, TItem item)
    {
        var field = typeof(TParent).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)!;
        var list = (List<TItem>)field.GetValue(parent)!;
        list.Add(item);
    }
}
