using BuildingBlocks.Domain;
using Identity.Domain.Entities;
using Listings.Domain.Entities;
using Listings.Domain.Enums;
using Listings.Domain.ValueObjects;
using Xunit;

namespace ProjectCars.UnitTests;

public sealed class DomainTests
{
    private static Car CreateSampleCar(Guid? sellerId = null) =>
        Car.Create(
            18500m, 2.0, "Автомат", "Седан", "Дизель", "Передний привод",
            190, 150000, 2015, "Черный", "Черный", "Кожа", "Отличное авто",
            "С пробегом", "Беларусь", new CarOptions { Abs = true, ClimateControl = true },
            Guid.NewGuid(), Guid.NewGuid(), sellerId ?? Guid.NewGuid());

    [Fact]
    public void Car_Hide_ShouldTransitionFromActiveToHidden_AndRejectSecondHide()
    {
        var car = CreateSampleCar();
        Assert.Equal(CarStatus.Active, car.Status);

        var first = car.Hide();
        Assert.True(first.IsSuccess);
        Assert.Equal(CarStatus.Hidden, car.Status);

        var second = car.Hide();
        Assert.True(second.IsFailure);
        Assert.Equal(ErrorType.Conflict, second.Error.Type);
    }

    [Fact]
    public void Car_Images_FirstImageIsMain_AndSetMainImageSwitchesMain()
    {
        var car = CreateSampleCar();
        var img1 = car.AddImage("http://minio/1.jpg");
        var img2 = car.AddImage("http://minio/2.jpg");

        Assert.True(img1.IsMain);
        Assert.False(img2.IsMain);

        var setResult = car.SetMainImage(img2.Id);
        Assert.True(setResult.IsSuccess);
        Assert.False(img1.IsMain);
        Assert.True(img2.IsMain);

        var missingResult = car.SetMainImage(Guid.NewGuid());
        Assert.True(missingResult.IsFailure);
        Assert.Equal(ErrorType.NotFound, missingResult.Error.Type);
    }

    [Fact]
    public void Car_RemoveMainImage_PromotesNextImage()
    {
        var car = CreateSampleCar();
        var img1 = car.AddImage("http://minio/1.jpg");
        var img2 = car.AddImage("http://minio/2.jpg");

        var removed = car.RemoveImage(img1.Id);
        Assert.NotNull(removed);
        Assert.Single(car.Images);
        Assert.True(img2.IsMain);
    }

    [Fact]
    public void RefreshToken_IsActive_ReflectsExpiryAndRevocation()
    {
        var active = RefreshToken.Create(Guid.NewGuid(), "hash1", DateTime.UtcNow.AddDays(1));
        Assert.True(active.IsActive);

        active.Revoke();
        Assert.False(active.IsActive);

        var expired = RefreshToken.Create(Guid.NewGuid(), "hash2", DateTime.UtcNow.AddMinutes(-1));
        Assert.False(expired.IsActive);
    }

    [Fact]
    public void GenerationReplica_MarkDeleted_AndUpdateRestores()
    {
        var replica = new GenerationReplica(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "C7", "A6", "Audi", 2011, 2018);
        Assert.False(replica.IsDeleted);

        replica.MarkDeleted();
        Assert.True(replica.IsDeleted);

        replica.Update(replica.ModelId, replica.BrandId, "C7 FL", "A6", "Audi", 2014, 2018);
        Assert.False(replica.IsDeleted);
    }
}
