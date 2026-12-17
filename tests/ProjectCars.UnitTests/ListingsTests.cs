using BuildingBlocks.Application.Storage;
using BuildingBlocks.Domain;
using Listings.Application.Features.Cars;
using Listings.Application.Features.Favourites;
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
    private static Car CreateCar(Guid sellerId, Guid? generationId = null, Guid? cityId = null) =>
        Car.Create(
            18500m, 2.0, "Автомат", "Седан", "Дизель", "Передний привод",
            190, 150000, 2015, "Черный", "Черный", "Кожа", "Описание",
            "С пробегом", "Беларусь", new CarOptions(),
            generationId ?? Guid.NewGuid(), cityId ?? Guid.NewGuid(), sellerId);

    [Fact]
    public void UpdateCarValidator_RejectsInvalidFieldsAndExceedingMaxLengths()
    {
        var validator = new UpdateCarCommandValidator();

        var invalid = new UpdateCarCommand(
            Guid.NewGuid(), Guid.NewGuid(), false,
            15000m, 2.0, "Неизвестная КПП", "Седан", "Дизель", "Передний привод",
            190, 150000, 1850, "", new string('x', 31), "", "Описание", "", "",
            new CarOptions(), Guid.NewGuid());

        var result = validator.Validate(invalid);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateCarCommand.TransmissionType));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateCarCommand.ProdYear));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateCarCommand.Color));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateCarCommand.InteriorColor));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateCarCommand.InteriorMaterial));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateCarCommand.CarState));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateCarCommand.RegistrationCountry));
    }

    [Fact]
    public async Task UpdateCarHandler_EnforcesIDOR_ValidatesYearAndCity_AndRefreshesReadOnlyDto()
    {
        var ownerId = Guid.NewGuid();
        var attackerId = Guid.NewGuid();
        var genId = Guid.NewGuid();
        var oldCityId = Guid.NewGuid();
        var newCityId = Guid.NewGuid();

        var car = CreateCar(ownerId, genId, oldCityId);
        var carRepo = Substitute.For<ICarRepository>();
        carRepo.GetByIdAsync(car.Id, true, Arg.Any<CancellationToken>()).Returns(car);
        carRepo.GetByIdReadOnlyAsync(car.Id, Arg.Any<CancellationToken>()).Returns(car);

        var refRepo = Substitute.For<IReferenceReplicaRepository>();
        refRepo.GetGenerationAsync(genId, Arg.Any<CancellationToken>())
            .Returns(new GenerationReplica(genId, Guid.NewGuid(), Guid.NewGuid(), "C7", "A6", "Audi", 2011, 2018));
        refRepo.GetCityAsync(newCityId, Arg.Any<CancellationToken>())
            .Returns(new CityReplica(newCityId, Guid.NewGuid(), "Брест", "Брестская область"));

        var uow = Substitute.For<IUnitOfWork>();
        var handler = new UpdateCarCommandHandler(carRepo, refRepo, Substitute.For<IFileUrlResolver>(), uow);

        UpdateCarCommand BuildCommand(Guid actorId, int prodYear, Guid cityId) => new(
            car.Id, actorId, false, 19500m, 2.0, "Автомат", "Седан", "Дизель", "Передний привод",
            190, 140000, prodYear, "Серый", "Черный", "Кожа", "Обновлено", "С пробегом", "Беларусь",
            new CarOptions(), cityId);

        // IDOR
        var forbidden = await handler.Handle(BuildCommand(attackerId, 2016, newCityId), default);
        Assert.True(forbidden.IsFailure);
        Assert.Equal(ListingsErrors.Forbidden, forbidden.Error);

        // ProdYear outside generation range
        var badYear = await handler.Handle(BuildCommand(ownerId, 2023, newCityId), default);
        Assert.True(badYear.IsFailure);
        Assert.Equal(ListingsErrors.ProdYearOutOfRange, badYear.Error);

        // Missing city
        var badCity = await handler.Handle(BuildCommand(ownerId, 2016, Guid.NewGuid()), default);
        Assert.True(badCity.IsFailure);
        Assert.Equal(ListingsErrors.CityNotFound, badCity.Error);

        // Success + reloads read-only projection
        var ok = await handler.Handle(BuildCommand(ownerId, 2016, newCityId), default);
        Assert.True(ok.IsSuccess);
        Assert.Equal(newCityId, car.CityId);
        await uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await carRepo.Received(1).GetByIdReadOnlyAsync(car.Id, Arg.Any<CancellationToken>());
    }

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
    public async Task DeleteCarHandler_EnforcesIDOR_AndDeletesAllImagesFromStorageAfterCommit()
    {
        var ownerId = Guid.NewGuid();
        var car = CreateCar(ownerId);
        car.AddImage("cars/1.jpg");
        car.AddImage("cars/2.jpg");

        var carRepo = Substitute.For<ICarRepository>();
        carRepo.GetByIdAsync(car.Id, true, Arg.Any<CancellationToken>()).Returns(car);
        var fileStorage = Substitute.For<IFileStorageService>();
        var uow = Substitute.For<IUnitOfWork>();

        var handler = new DeleteCarCommandHandler(carRepo, fileStorage, uow);

        var forbidden = await handler.Handle(new DeleteCarCommand(car.Id, Guid.NewGuid(), false), default);
        Assert.True(forbidden.IsFailure);
        Assert.Equal(ListingsErrors.Forbidden, forbidden.Error);
        await fileStorage.DidNotReceive().DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());

        var ok = await handler.Handle(new DeleteCarCommand(car.Id, ownerId, false), default);
        Assert.True(ok.IsSuccess);
        carRepo.Received(1).Remove(car);
        await uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await fileStorage.Received(1).DeleteAsync("cars/1.jpg", Arg.Any<CancellationToken>());
        await fileStorage.Received(1).DeleteAsync("cars/2.jpg", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddCarImagesHandler_RejectsOverTenImages_AndRollsBackPartialUploadsOnFailure()
    {
        var ownerId = Guid.NewGuid();
        var car = CreateCar(ownerId);
        for (var i = 0; i < 9; i++)
        {
            car.AddImage($"cars/existing-{i}.jpg");
        }

        var carRepo = Substitute.For<ICarRepository>();
        carRepo.GetByIdReadOnlyAsync(car.Id, Arg.Any<CancellationToken>()).Returns(car);
        var fileStorage = Substitute.For<IFileStorageService>();
        var urlResolver = Substitute.For<IFileUrlResolver>();

        var handler = new AddCarImagesCommandHandler(carRepo, fileStorage, urlResolver);

        // 9 existing + 2 new = 11 > 10 -> TooManyImages
        using var f1 = new FileUpload(new MemoryStream([1]), "a.jpg", "image/jpeg", 10);
        using var f2 = new FileUpload(new MemoryStream([2]), "b.jpg", "image/jpeg", 10);
        var tooMany = await handler.Handle(new AddCarImagesCommand(car.Id, ownerId, false, [f1, f2]), default);
        Assert.True(tooMany.IsFailure);
        Assert.Equal(ListingsErrors.TooManyImages, tooMany.Error);

        // Now test partial upload rollback on a fresh car with 0 images
        var freshCar = CreateCar(ownerId);
        carRepo.GetByIdReadOnlyAsync(freshCar.Id, Arg.Any<CancellationToken>()).Returns(freshCar);

        var uploadAttempt = 0;
        fileStorage.UploadImageAsync(Arg.Any<FileUpload>(), "cars", ImageFormat.Jpeg, 75, Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                uploadAttempt++;
                return uploadAttempt == 1
                    ? Result.Success("cars/uploaded-1.jpg")
                    : Result.Failure<string>(Error.Validation("Storage.InvalidImage", "Corrupt file"));
            });

        using var f3 = new FileUpload(new MemoryStream([1]), "ok.jpg", "image/jpeg", 10);
        using var f4 = new FileUpload(new MemoryStream([2]), "bad.jpg", "image/jpeg", 10);
        var partialFail = await handler.Handle(new AddCarImagesCommand(freshCar.Id, ownerId, false, [f3, f4]), default);

        Assert.True(partialFail.IsFailure);
        Assert.Equal("Storage.InvalidImage", partialFail.Error.Code);
        await fileStorage.Received(1).DeleteAsync("cars/uploaded-1.jpg", Arg.Any<CancellationToken>());

        // Test post-lock race condition: pre-check sees 0 images, but locked car already has 10 -> cleans up S3 & returns TooManyImages
        var racedCar = CreateCar(ownerId);
        for (var i = 0; i < 10; i++) racedCar.AddImage($"cars/already-{i}.jpg");
        carRepo.ExecuteWithCarLockAsync(
                freshCar.Id,
                Arg.Any<Func<Car?, CancellationToken, Task<Result<IReadOnlyList<Listings.Application.DTOs.CarImageDto>>>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<Car?, CancellationToken, Task<Result<IReadOnlyList<Listings.Application.DTOs.CarImageDto>>>>>()(racedCar, default));
        fileStorage.UploadImageAsync(Arg.Any<FileUpload>(), "cars", ImageFormat.Jpeg, 75, Arg.Any<CancellationToken>())
            .Returns(Result.Success("cars/raced-upload.jpg"));

        using var f5 = new FileUpload(new MemoryStream([3]), "race.jpg", "image/jpeg", 10);
        var raceLimit = await handler.Handle(new AddCarImagesCommand(freshCar.Id, ownerId, false, [f5]), default);
        Assert.True(raceLimit.IsFailure);
        Assert.Equal(ListingsErrors.TooManyImages, raceLimit.Error);
        await fileStorage.Received(1).DeleteAsync("cars/raced-upload.jpg", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RemoveAndSetMainImageHandlers_EnforceIDOR_AndHandleMissingImage()
    {
        var ownerId = Guid.NewGuid();
        var car = CreateCar(ownerId);
        var img1 = car.AddImage("cars/1.jpg");
        var img2 = car.AddImage("cars/2.jpg");

        var carRepo = Substitute.For<ICarRepository>();
        carRepo.ExecuteWithCarLockAsync(
                car.Id,
                Arg.Any<Func<Car?, CancellationToken, Task<Result>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<Car?, CancellationToken, Task<Result>>>()(car, default));
        carRepo.ExecuteWithCarLockAsync(
                car.Id,
                Arg.Any<Func<Car?, CancellationToken, Task<Result<string>>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<Car?, CancellationToken, Task<Result<string>>>>()(car, default));
        var fileStorage = Substitute.For<IFileStorageService>();

        var setMainHandler = new SetMainCarImageCommandHandler(carRepo);
        Assert.Equal(ListingsErrors.Forbidden,
            (await setMainHandler.Handle(new SetMainCarImageCommand(car.Id, img2.Id, Guid.NewGuid(), false), default)).Error);
        Assert.Equal(ListingsErrors.ImageNotFound,
            (await setMainHandler.Handle(new SetMainCarImageCommand(car.Id, Guid.NewGuid(), ownerId, false), default)).Error);
        Assert.True((await setMainHandler.Handle(new SetMainCarImageCommand(car.Id, img2.Id, ownerId, false), default)).IsSuccess);
        Assert.True(img2.IsMain);

        var removeHandler = new RemoveCarImageCommandHandler(carRepo, fileStorage);
        Assert.Equal(ListingsErrors.Forbidden,
            (await removeHandler.Handle(new RemoveCarImageCommand(car.Id, img1.Id, Guid.NewGuid(), false), default)).Error);
        Assert.Equal(ListingsErrors.ImageNotFound,
            (await removeHandler.Handle(new RemoveCarImageCommand(car.Id, Guid.NewGuid(), ownerId, false), default)).Error);
        Assert.True((await removeHandler.Handle(new RemoveCarImageCommand(car.Id, img1.Id, ownerId, false), default)).IsSuccess);
        await fileStorage.Received(1).DeleteAsync("cars/1.jpg", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetCarByIdHandler_HidesHiddenCarFromNonOwners_AndIncrementsViewsOnlyForNonOwnerViewers()
    {
        var ownerId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var hiddenCar = CreateCar(ownerId);
        hiddenCar.Hide();

        var activeCar = CreateCar(ownerId);

        var carRepo = Substitute.For<ICarRepository>();
        carRepo.GetByIdReadOnlyAsync(hiddenCar.Id, Arg.Any<CancellationToken>()).Returns(hiddenCar);
        carRepo.GetByIdReadOnlyAsync(activeCar.Id, Arg.Any<CancellationToken>()).Returns(activeCar);

        var handler = new GetCarByIdQueryHandler(carRepo, Substitute.For<IFileUrlResolver>());

        // Guest cannot see Hidden car
        var guestHidden = await handler.Handle(new GetCarByIdQuery(hiddenCar.Id, ActorUserId: null, IsAdmin: false), default);
        Assert.True(guestHidden.IsFailure);
        Assert.Equal(ListingsErrors.CarNotFound, guestHidden.Error);

        // Owner sees Hidden car without inflating views
        var ownerHidden = await handler.Handle(new GetCarByIdQuery(hiddenCar.Id, ActorUserId: ownerId, IsAdmin: false), default);
        Assert.True(ownerHidden.IsSuccess);
        await carRepo.DidNotReceive().IncrementViewsAsync(hiddenCar.Id, Arg.Any<CancellationToken>());

        // Owner and Admin viewing Active car do NOT inflate views
        Assert.True((await handler.Handle(new GetCarByIdQuery(activeCar.Id, ActorUserId: ownerId, IsAdmin: false), default)).IsSuccess);
        Assert.True((await handler.Handle(new GetCarByIdQuery(activeCar.Id, ActorUserId: viewerId, IsAdmin: true), default)).IsSuccess);
        await carRepo.DidNotReceive().IncrementViewsAsync(activeCar.Id, Arg.Any<CancellationToken>());

        // Regular viewer DOES increment views
        var viewerResult = await handler.Handle(new GetCarByIdQuery(activeCar.Id, ActorUserId: viewerId, IsAdmin: false), default);
        Assert.True(viewerResult.IsSuccess);
        await carRepo.Received(1).IncrementViewsAsync(activeCar.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public void SearchCarsValidator_RejectsInvertedRangesAndOverlongSearchText()
    {
        var validator = new SearchCarsQueryValidator();

        var invalid = new SearchCarsQuery(new CarSearchCriteria
        {
            MinPrice = 20000m,
            MaxPrice = 10000m,
            MinYear = 2020,
            MaxYear = 2015,
            MinMileage = -10,
            SearchText = new string('a', 201)
        });

        var result = validator.Validate(invalid);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName.Contains(nameof(CarSearchCriteria.MaxPrice)));
        Assert.Contains(result.Errors, e => e.PropertyName.Contains(nameof(CarSearchCriteria.MaxYear)));
        Assert.Contains(result.Errors, e => e.PropertyName.Contains(nameof(CarSearchCriteria.MinMileage)));
        Assert.Contains(result.Errors, e => e.PropertyName.Contains(nameof(CarSearchCriteria.SearchText)));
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
    public async Task CreateCarHandler_AllowsZeroImages_ForJsonEndpoint_AndEnsuresSellerReplica()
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
        var carRepo = Substitute.For<ICarRepository>();
        var uow = Substitute.For<IUnitOfWork>();

        var handler = new CreateCarCommandHandler(carRepo, refRepo, fileStorage, Substitute.For<IFileUrlResolver>(), uow);

        var command = new CreateCarCommand(
            18500m, 2.0, "Автомат", "Седан", "Дизель", "Передний привод",
            190, 150000, 2015, "Черный", "Черный", "Кожа", "Описание",
            "С пробегом", "Беларусь", new CarOptions(), genId, cityId,
            sellerId, "Yury", "Test", "+375291234567", []);

        var result = await handler.Handle(command, default);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Images);
        await refRepo.Received(1).EnsureSellerExistsAsync(sellerId, "Yury", "Test", "+375291234567", Arg.Any<CancellationToken>());
        await fileStorage.DidNotReceive().UploadImageAsync(Arg.Any<FileUpload>(), Arg.Any<string>(), Arg.Any<ImageFormat>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
        await carRepo.Received(1).AddAsync(Arg.Any<Car>(), Arg.Any<CancellationToken>());
        await uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FavouriteHandlers_CoverAddConflictRemoveNotFoundAndResolvedUrls()
    {
        var userId = Guid.NewGuid();
        var car = CreateCar(Guid.NewGuid());
        car.AddImage("cars/fav.jpg");

        var carRepo = Substitute.For<ICarRepository>();
        carRepo.GetByIdAsync(car.Id, false, Arg.Any<CancellationToken>()).Returns(car);

        var favRepo = Substitute.For<IFavouriteRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        var addHandler = new AddFavouriteCommandHandler(carRepo, favRepo, uow);

        // Missing car
        Assert.Equal(ListingsErrors.CarNotFound, (await addHandler.Handle(new AddFavouriteCommand(userId, Guid.NewGuid()), default)).Error);

        // Hidden or Sold car cannot be favourited (prevents IDOR oracle)
        var hiddenCar = CreateCar(Guid.NewGuid());
        hiddenCar.Hide();
        carRepo.GetByIdAsync(hiddenCar.Id, false, Arg.Any<CancellationToken>()).Returns(hiddenCar);
        Assert.Equal(ListingsErrors.CarNotFound, (await addHandler.Handle(new AddFavouriteCommand(userId, hiddenCar.Id), default)).Error);

        // Already in favourites
        favRepo.ExistsAsync(userId, car.Id, Arg.Any<CancellationToken>()).Returns(true);
        Assert.Equal(ListingsErrors.AlreadyInFavourites, (await addHandler.Handle(new AddFavouriteCommand(userId, car.Id), default)).Error);

        // Add succeeds
        favRepo.ExistsAsync(userId, car.Id, Arg.Any<CancellationToken>()).Returns(false);
        Assert.True((await addHandler.Handle(new AddFavouriteCommand(userId, car.Id), default)).IsSuccess);
        await favRepo.Received(1).AddAsync(Arg.Is<UserFavouriteCar>(f => f.UserId == userId && f.CarId == car.Id), Arg.Any<CancellationToken>());

        // Remove missing
        var removeHandler = new RemoveFavouriteCommandHandler(favRepo, uow);
        Assert.Equal(ListingsErrors.NotInFavourites, (await removeHandler.Handle(new RemoveFavouriteCommand(userId, car.Id), default)).Error);

        // Remove existing
        var fav = new UserFavouriteCar(userId, car.Id);
        favRepo.GetAsync(userId, car.Id, Arg.Any<CancellationToken>()).Returns(fav);
        Assert.True((await removeHandler.Handle(new RemoveFavouriteCommand(userId, car.Id), default)).IsSuccess);
        favRepo.Received(1).Remove(fav);

        // GetUserFavourites returns PagedResult with resolved image URLs
        favRepo.GetUserFavouritesAsync(userId, 1, 20, Arg.Any<CancellationToken>()).Returns(([car], 1));
        var urlResolver = Substitute.For<IFileUrlResolver>();
        urlResolver.Resolve("cars/fav.jpg").Returns("http://cdn/projectcars/cars/fav.jpg");

        var queryHandler = new GetUserFavouritesQueryHandler(favRepo, urlResolver);
        var paged = await queryHandler.Handle(new GetUserFavouritesQuery(userId), default);
        Assert.True(paged.IsSuccess);
        Assert.Equal(1, paged.Value.TotalCount);
        Assert.Single(paged.Value.Items);
        Assert.Equal("http://cdn/projectcars/cars/fav.jpg", paged.Value.Items[0].Images[0].ImageUrl);

        // GetUserFavouriteIds returns all favourite car IDs
        IReadOnlyList<Guid> expectedIds = [car.Id];
        favRepo.GetUserFavouriteIdsAsync(userId, Arg.Any<CancellationToken>()).Returns(expectedIds);
        var idsHandler = new GetUserFavouriteIdsQueryHandler(favRepo);
        var idsResult = await idsHandler.Handle(new GetUserFavouriteIdsQuery(userId), default);
        Assert.True(idsResult.IsSuccess);
        Assert.Equal([car.Id], idsResult.Value);
    }
}
