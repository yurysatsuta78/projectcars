using BuildingBlocks.Contracts.Events;
using Listings.Domain.Entities;
using Listings.Domain.ValueObjects;
using Listings.Infrastructure.Messaging;
using Listings.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Xunit;

namespace ProjectCars.UnitTests;

public sealed class ReferenceConsumersTests
{
    private static ListingsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ListingsDbContext>()
            .UseInMemoryDatabase($"listings-test-{Guid.NewGuid()}")
            .Options;
        return new ListingsDbContext(options);
    }

    private static ConsumeContext<T> CreateContext<T>(T message) where T : class
    {
        var ctx = Substitute.For<ConsumeContext<T>>();
        ctx.Message.Returns(message);
        ctx.CancellationToken.Returns(CancellationToken.None);
        return ctx;
    }

    [Fact]
    public async Task GenerationDeletedConsumer_UnconditionallySoftDeletes_PreventingFkRaces()
    {
        await using var db = CreateDbContext();

        var unusedGenId = Guid.NewGuid();
        var usedGenId = Guid.NewGuid();
        var cityId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();

        db.Generations.AddRange(
            new GenerationReplica(unusedGenId, Guid.NewGuid(), Guid.NewGuid(), "Unused", "A4", "Audi", 2015, 2020),
            new GenerationReplica(usedGenId, Guid.NewGuid(), Guid.NewGuid(), "C7", "A6", "Audi", 2011, 2018));
        db.Cities.Add(new CityReplica(cityId, Guid.NewGuid(), "Минск", "Минская область"));
        db.Sellers.Add(new SellerReplica(sellerId, "Yury", "Test", "+375291234567"));
        db.Cars.Add(Car.Create(
            18000m, 2.0, "Автомат", "Седан", "Дизель", "Передний привод",
            190, 150000, 2015, "Черный", "Черный", "Кожа", "Desc", "С пробегом", "Беларусь",
            new CarOptions(), usedGenId, cityId, sellerId));
        await db.SaveChangesAsync();

        var consumer = new GenerationDeletedConsumer(db);

        await consumer.Consume(CreateContext(new GenerationDeletedEvent(unusedGenId)));
        var unusedReplica = await db.Generations.FindAsync(unusedGenId);
        Assert.NotNull(unusedReplica);
        Assert.True(unusedReplica!.IsDeleted);

        await consumer.Consume(CreateContext(new GenerationDeletedEvent(usedGenId)));
        var usedReplica = await db.Generations.FindAsync(usedGenId);
        Assert.NotNull(usedReplica);
        Assert.True(usedReplica!.IsDeleted);
    }

    [Fact]
    public async Task CityDeletedConsumer_UnconditionallySoftDeletes_PreventingFkRaces()
    {
        await using var db = CreateDbContext();

        var genId = Guid.NewGuid();
        var unusedCityId = Guid.NewGuid();
        var usedCityId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();

        db.Generations.Add(new GenerationReplica(genId, Guid.NewGuid(), Guid.NewGuid(), "C7", "A6", "Audi", 2011, 2018));
        db.Cities.AddRange(
            new CityReplica(unusedCityId, Guid.NewGuid(), "Гродно", "Гродненская область"),
            new CityReplica(usedCityId, Guid.NewGuid(), "Минск", "Минская область"));
        db.Sellers.Add(new SellerReplica(sellerId, "Yury", "Test", "+375291234567"));
        db.Cars.Add(Car.Create(
            18000m, 2.0, "Автомат", "Седан", "Дизель", "Передний привод",
            190, 150000, 2015, "Черный", "Черный", "Кожа", "Desc", "С пробегом", "Беларусь",
            new CarOptions(), genId, usedCityId, sellerId));
        await db.SaveChangesAsync();

        var consumer = new CityDeletedConsumer(db);

        await consumer.Consume(CreateContext(new CityDeletedEvent(unusedCityId)));
        var unusedCity = await db.Cities.FindAsync(unusedCityId);
        Assert.NotNull(unusedCity);
        Assert.True(unusedCity!.IsDeleted);

        await consumer.Consume(CreateContext(new CityDeletedEvent(usedCityId)));
        var usedCity = await db.Cities.FindAsync(usedCityId);
        Assert.NotNull(usedCity);
        Assert.True(usedCity!.IsDeleted);
    }

    [Fact]
    public async Task RenameConsumers_PropagateBrandModelAndRegionRenamesToReplicas()
    {
        await using var db = CreateDbContext();

        var brandId = Guid.NewGuid();
        var modelId = Guid.NewGuid();
        var genId = Guid.NewGuid();
        var regionId = Guid.NewGuid();
        var cityId = Guid.NewGuid();

        db.Generations.Add(new GenerationReplica(genId, modelId, brandId, "C7", "A6", "Audi", 2011, 2018));
        db.Cities.Add(new CityReplica(cityId, regionId, "Минск", "Минская"));
        await db.SaveChangesAsync();

        await new BrandUpsertedConsumer(db).Consume(CreateContext(new BrandUpsertedEvent(brandId, "Audi AG", null)));
        await new ModelUpsertedConsumer(db).Consume(CreateContext(new ModelUpsertedEvent(modelId, brandId, "A6 Avant")));
        await new RegionUpsertedConsumer(db).Consume(CreateContext(new RegionUpsertedEvent(regionId, "Минская область")));

        var gen = await db.Generations.FindAsync(genId);
        var city = await db.Cities.FindAsync(cityId);

        Assert.Equal("Audi AG", gen!.BrandName);
        Assert.Equal("A6 Avant", gen.ModelName);
        Assert.Equal("Минская область", city!.RegionName);
    }

    [Fact]
    public async Task UserProfileUpdatedConsumer_UpsertsSellerReplica_AndIgnoresStaleOutOfOrderEvents()
    {
        await using var db = CreateDbContext();
        var userId = Guid.NewGuid();
        var t1 = new DateTime(2026, 12, 13, 10, 0, 0, DateTimeKind.Utc);
        var t2 = t1.AddMinutes(5);
        var tOlder = t1.AddMinutes(-5);

        var consumer = new UserProfileUpdatedConsumer(db);
        await consumer.Consume(CreateContext(new UserProfileUpdatedEvent(userId, "Ivan", "Petrov", "+375291112233", t1)));

        var created = await db.Sellers.FindAsync(userId);
        Assert.NotNull(created);
        Assert.Equal("Ivan", created!.Name);
        Assert.Equal("+375291112233", created.PhoneNumber);
        Assert.Equal(t1, created.UpdatedAtUtc);

        // Newer event updates replica
        await consumer.Consume(CreateContext(new UserProfileUpdatedEvent(userId, "Ivan", "Sidorov", "+375299998877", t2)));
        var updated = await db.Sellers.FindAsync(userId);
        Assert.Equal("Sidorov", updated!.Surname);
        Assert.Equal("+375299998877", updated.PhoneNumber);
        Assert.Equal(t2, updated.UpdatedAtUtc);

        // Out-of-order older event MUST be ignored
        await consumer.Consume(CreateContext(new UserProfileUpdatedEvent(userId, "Stale", "Name", "+375290000000", tOlder)));
        var stillLatest = await db.Sellers.FindAsync(userId);
        Assert.Equal("Sidorov", stillLatest!.Surname);
        Assert.Equal("+375299998877", stillLatest.PhoneNumber);
        Assert.Equal(t2, stillLatest.UpdatedAtUtc);
    }
}
