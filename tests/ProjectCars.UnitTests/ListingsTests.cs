using BuildingBlocks.Application.Storage;
using BuildingBlocks.Domain;
using Listings.Application.Features.Cars;
using Listings.Domain.Entities;
using Listings.Domain.Enums;
using Listings.Domain.Errors;
using Listings.Domain.Repositories;
using Listings.Domain.ValueObjects;
using NSubstitute;
using Xunit;

namespace ProjectCars.UnitTests;

public sealed class ListingsTests
{
    private static Car CreateCar(Guid sellerId) =>
        Car.Create(
            18500m, 2.0, "Автомат", "Седан", "Дизель", "Передний привод",
            190, 150000, 2015, "Черный", "Черный", "Кожа", "Описание",
            "С пробегом", "Беларусь", new CarOptions(), Guid.NewGuid(), Guid.NewGuid(), sellerId);

    [Fact]
    public async Task ChangeCarStatusHandler_BlocksNonOwnerNonAdmin_IDORProtection()
    {
        var ownerId = Guid.NewGuid();
        var attackerId = Guid.NewGuid();
        var car = CreateCar(ownerId);

        var carRepo = Substitute.For<ICarRepository>();
        carRepo.GetByIdAsync(car.Id, false, Arg.Any<CancellationToken>()).Returns(car);

        var handler = new ChangeCarStatusCommandHandler(carRepo, Substitute.For<IUnitOfWork>());

        var forbiddenResult = await handler.Handle(
            new ChangeCarStatusCommand(car.Id, attackerId, IsAdmin: false, CarStatus.Hidden), default);

        Assert.True(forbiddenResult.IsFailure);
        Assert.Equal(ListingsErrors.Forbidden, forbiddenResult.Error);
        Assert.Equal(CarStatus.Active, car.Status);

        var adminResult = await handler.Handle(
            new ChangeCarStatusCommand(car.Id, attackerId, IsAdmin: true, CarStatus.Hidden), default);

        Assert.True(adminResult.IsSuccess);
        Assert.Equal(CarStatus.Hidden, car.Status);
    }

    [Fact]
    public async Task GetCarByIdHandler_HidesHiddenCarFromNonOwners_AndAllowsOwner()
    {
        var ownerId = Guid.NewGuid();
        var car = CreateCar(ownerId);
        car.Hide();

        var carRepo = Substitute.For<ICarRepository>();
        carRepo.GetByIdAsync(car.Id, true, Arg.Any<CancellationToken>()).Returns(car);

        var handler = new GetCarByIdQueryHandler(carRepo, Substitute.For<IFileUrlResolver>());

        var guestResult = await handler.Handle(new GetCarByIdQuery(car.Id, ActorUserId: null, IsAdmin: false), default);
        Assert.True(guestResult.IsFailure);
        Assert.Equal(ListingsErrors.CarNotFound, guestResult.Error);

        var ownerResult = await handler.Handle(new GetCarByIdQuery(car.Id, ActorUserId: ownerId, IsAdmin: false), default);
        Assert.True(ownerResult.IsSuccess);
        await carRepo.Received(1).IncrementViewsAsync(car.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateCarHandler_RejectsProdYearOutsideGenerationRange()
    {
        var genId = Guid.NewGuid();
        var cityId = Guid.NewGuid();
        var refRepo = Substitute.For<IReferenceReplicaRepository>();
        refRepo.GetGenerationAsync(genId, Arg.Any<CancellationToken>())
            .Returns(new GenerationReplica(genId, Guid.NewGuid(), Guid.NewGuid(), "C7", "A6", "Audi", 2011, 2018));

        var handler = new CreateCarCommandHandler(
            Substitute.For<ICarRepository>(),
            refRepo,
            Substitute.For<IFileStorageService>(),
            Substitute.For<IFileUrlResolver>(),
            Substitute.For<IUnitOfWork>());

        using var img = new FileUpload(new MemoryStream([1, 2, 3]), "car.jpg", "image/jpeg", 100);
        var command = new CreateCarCommand(
            18500m, 2.0, "Автомат", "Седан", "Дизель", "Передний привод",
            190, 150000, 2022, "Черный", "Черный", "Кожа", "Описание",
            "С пробегом", "Беларусь", new CarOptions(), genId, cityId,
            Guid.NewGuid(), "Yury", "Test", "+375291234567", [img]);

        var result = await handler.Handle(command, default);

        Assert.True(result.IsFailure);
        Assert.Equal(ListingsErrors.ProdYearOutOfRange, result.Error);
    }

    [Fact]
    public async Task CreateCarHandler_EnsuresSellerReplicaExists_WhenValid()
    {
        var genId = Guid.NewGuid();
        var cityId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();

        var refRepo = Substitute.For<IReferenceReplicaRepository>();
        refRepo.GetGenerationAsync(genId, Arg.Any<CancellationToken>())
            .Returns(new GenerationReplica(genId, Guid.NewGuid(), Guid.NewGuid(), "C7", "A6", "Audi", 2011, 2018));
        refRepo.GetCityAsync(cityId, Arg.Any<CancellationToken>())
            .Returns(new CityReplica(cityId, Guid.NewGuid(), "Минск", "Минская область"));

        var fileStorage = Substitute.For<IFileStorageService>();
        fileStorage.UploadImageAsync(Arg.Any<FileUpload>(), "cars", ImageFormat.Jpeg, 75, Arg.Any<CancellationToken>())
            .Returns(Result.Success("http://minio/cars/1.jpg"));

        var carRepo = Substitute.For<ICarRepository>();
        var uow = Substitute.For<IUnitOfWork>();

        var handler = new CreateCarCommandHandler(carRepo, refRepo, fileStorage, Substitute.For<IFileUrlResolver>(), uow);

        using var img = new FileUpload(new MemoryStream([1, 2, 3]), "car.jpg", "image/jpeg", 100);
        var command = new CreateCarCommand(
            18500m, 2.0, "Автомат", "Седан", "Дизель", "Передний привод",
            190, 150000, 2015, "Черный", "Черный", "Кожа", "Описание",
            "С пробегом", "Беларусь", new CarOptions(), genId, cityId,
            sellerId, "Yury", "Test", "+375291234567", [img]);

        var result = await handler.Handle(command, default);

        Assert.True(result.IsSuccess);
        await refRepo.Received(1).EnsureSellerExistsAsync(sellerId, "Yury", "Test", "+375291234567", Arg.Any<CancellationToken>());
        await carRepo.Received(1).AddAsync(Arg.Any<Car>(), Arg.Any<CancellationToken>());
        await uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
