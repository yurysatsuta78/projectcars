using BuildingBlocks.Application.Caching;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using Catalog.Application.Abstractions;
using Catalog.Application.Features.Brands;
using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using NSubstitute;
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
    public async Task DeleteBrandHandler_DeletesBrandAndInvalidatesCacheAndPublishesBeforeSave()
    {
        var brand = Brand.Create("Audi", "http://minio/brands/audi.png");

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
        await fileStorage.Received(1).DeleteAsync("http://minio/brands/audi.png", Arg.Any<CancellationToken>());
        await cache.Received(1).RemoveAsync(CatalogCacheKeys.BrandsAll, Arg.Any<CancellationToken>());
        await cache.Received(1).RemoveAsync(CatalogCacheKeys.ModelsByBrand(brand.Id), Arg.Any<CancellationToken>());
    }
}
