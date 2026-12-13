using BuildingBlocks.Domain;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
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
    public void Car_UnhideAndMarkAsSold_EnforceStateMachineTransitions()
    {
        var car = CreateSampleCar();

        // Unhiding an already active car must fail with Conflict
        var unhideActive = car.Unhide();
        Assert.True(unhideActive.IsFailure);
        Assert.Equal(ErrorType.Conflict, unhideActive.Error.Type);

        // Hide -> Unhide succeeds
        Assert.True(car.Hide().IsSuccess);
        var unhideHidden = car.Unhide();
        Assert.True(unhideHidden.IsSuccess);
        Assert.Equal(CarStatus.Active, car.Status);

        // MarkAsSold succeeds once, fails second time
        Assert.True(car.MarkAsSold().IsSuccess);
        Assert.Equal(CarStatus.Sold, car.Status);

        var secondSold = car.MarkAsSold();
        Assert.True(secondSold.IsFailure);
        Assert.Equal(ErrorType.Conflict, secondSold.Error.Type);
    }

    [Fact]
    public void Car_Images_FirstImageIsMain_AndSetMainImageSwitchesMain()
    {
        var car = CreateSampleCar();
        var img1 = car.AddImage("cars/1.jpg");
        var img2 = car.AddImage("cars/2.jpg");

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
    public void Car_RemoveMiddleImageAndAddNew_MaintainsUniqueContiguousSortOrder()
    {
        var car = CreateSampleCar();
        var img0 = car.AddImage("cars/0.jpg");
        var img1 = car.AddImage("cars/1.jpg");
        var img2 = car.AddImage("cars/2.jpg");

        Assert.Equal([0, 1, 2], car.Images.Select(i => i.SortOrder).ToArray());

        var removed = car.RemoveImage(img1.Id);
        Assert.NotNull(removed);
        Assert.Equal([0, 1], car.Images.OrderBy(i => i.SortOrder).Select(i => i.SortOrder).ToArray());
        Assert.Equal(0, img0.SortOrder);
        Assert.Equal(1, img2.SortOrder);

        var img3 = car.AddImage("cars/3.jpg");
        Assert.Equal(2, img3.SortOrder);
        Assert.Equal([0, 1, 2], car.Images.OrderBy(i => i.SortOrder).Select(i => i.SortOrder).ToArray());
        Assert.Equal(3, car.Images.Select(i => i.SortOrder).Distinct().Count());
    }

    [Fact]
    public void Car_RemoveMainImage_PromotesNextImage()
    {
        var car = CreateSampleCar();
        var img1 = car.AddImage("cars/1.jpg");
        var img2 = car.AddImage("cars/2.jpg");

        var removed = car.RemoveImage(img1.Id);
        Assert.NotNull(removed);
        Assert.Single(car.Images);
        Assert.True(img2.IsMain);
        Assert.Equal(0, img2.SortOrder);
    }

    [Fact]
    public void User_SetRoles_ReplacesExistingRolesWithoutDuplicates()
    {
        var user = User.Create("Yury", "Test", "+375291234567", "hash");
        var userRole = new Role((int)RoleType.User, "User");
        var adminRole = new Role((int)RoleType.Admin, "Admin");

        user.AddRole(userRole);
        user.AddRole(userRole);
        Assert.Single(user.Roles);

        user.SetRoles([adminRole, adminRole, userRole]);
        Assert.Equal(2, user.Roles.Count);
        Assert.Contains(user.Roles, r => r.Id == (int)RoleType.Admin);
        Assert.Contains(user.Roles, r => r.Id == (int)RoleType.User);

        user.SetRoles([userRole]);
        Assert.Single(user.Roles);
        Assert.Equal((int)RoleType.User, user.Roles.Single().Id);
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
