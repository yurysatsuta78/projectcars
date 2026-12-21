using Auctions.Application.Abstractions;
using Auctions.Application.Features.Bidding;
using Auctions.Domain.Entities;
using Auctions.Domain.Enums;
using Auctions.Infrastructure.Locking;
using Auctions.Infrastructure.Persistence;
using Auctions.Infrastructure.Persistence.Repositories;
using Billing.Application.Abstractions;
using Billing.Application.Features.Checkout;
using Billing.Application.Features.Deposits;
using Billing.Domain.Enums;
using Billing.Infrastructure.Payments;
using Billing.Infrastructure.Persistence;
using Billing.Infrastructure.Persistence.Mongo;
using Billing.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using NSubstitute;
using StackExchange.Redis;
using Testcontainers.MongoDb;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;
using Xunit;

namespace ProjectCars.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class AuctionsAndBillingIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:17-alpine")
        .WithDatabase("projectcars_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly RedisContainer _redis = new RedisBuilder()
        .WithImage("redis:7-alpine")
        .Build();

    private readonly MongoDbContainer _mongo = new MongoDbBuilder()
        .WithImage("mongo:7")
        .Build();

    public async Task InitializeAsync()
    {
        await Task.WhenAll(
            _postgres.StartAsync(),
            _redis.StartAsync(),
            _mongo.StartAsync());
    }

    public async Task DisposeAsync()
    {
        await Task.WhenAll(
            _postgres.DisposeAsync().AsTask(),
            _redis.DisposeAsync().AsTask(),
            _mongo.DisposeAsync().AsTask());
    }

    [Fact]
    public async Task ConcurrentBids_WithRedisDistributedLock_AcceptsExactlyOneForSameAmount()
    {
        var dbOptions = new DbContextOptionsBuilder<AuctionsDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        await using (var setupDb = new AuctionsDbContext(dbOptions))
        {
            await setupDb.Database.EnsureCreatedAsync();
        }

        var sellerId = Guid.NewGuid();
        var genId = Guid.NewGuid();
        var cityId = Guid.NewGuid();
        var bidderIds = Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToList();
        var now = DateTime.UtcNow;

        Guid lotId;
        await using (var seedDb = new AuctionsDbContext(dbOptions))
        {
            seedDb.Generations.Add(new GenerationReplica(genId, Guid.NewGuid(), Guid.NewGuid(), "G20", "3 Series", "BMW", 2019, 2025));
            seedDb.Cities.Add(new CityReplica(cityId, Guid.NewGuid(), "Минск", "Минская область"));
            seedDb.Users.Add(new UserReplica(sellerId, "Продавец", "Тест", "+375291111111"));
            foreach (var bId in bidderIds)
            {
                seedDb.Users.Add(new UserReplica(bId, "Покупатель", "Тест", "+375292222222"));
            }

            var lot = AuctionLot.Create(
                sellerId, genId, cityId, 2021, 30_000, 2.0, 258,
                "Бензин", "Автомат", "Задний", "Седан", "Синий",
                "Чёрный", "Кожа", "Отличное", "Беларусь", "Описание",
                "1HGCM82633A004352", null, 20_000m, 500m, null, 24, null, now).Value;

            lot.MarkSellerDepositFrozen(now);
            lot.Approve(true, null, true, null, now);
            seedDb.AuctionLots.Add(lot);
            lotId = lot.Id;

            foreach (var bId in bidderIds)
            {
                seedDb.BidderLotDeposits.Add(new BidderLotDeposit(lotId, bId, Guid.NewGuid(), 50m, now));
            }

            await seedDb.SaveChangesAsync();
        }

        using var mux = await ConnectionMultiplexer.ConnectAsync(_redis.GetConnectionString());
        var lockService = new RedisDistributedLockService(mux);
        var publisher = Substitute.For<IAuctionEventPublisher>();
        var notifier = Substitute.For<IAuctionRealtimeNotifier>();

        var tasks = bidderIds.Select(async bidderId =>
        {
            await using var db = new AuctionsDbContext(dbOptions);
            var handler = new PlaceBidCommandHandler(
                new AuctionLotRepository(db),
                new BidderLotDepositRepository(db),
                new AuctionReferenceRepository(db),
                lockService,
                publisher,
                notifier,
                db);

            return await handler.Handle(new PlaceBidCommand(lotId, bidderId, 20_000m), CancellationToken.None);
        });

        var results = await Task.WhenAll(tasks);

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.Equal(5, results.Count(r => r.IsFailure && r.Error.Code == "Auctions.BidTooLow"));

        await using var verifyDb = new AuctionsDbContext(dbOptions);
        var finalLot = await verifyDb.AuctionLots.AsNoTracking().FirstAsync(l => l.Id == lotId);
        Assert.Equal(1, finalLot.BidCount);
        Assert.Equal(20_000m, finalLot.CurrentPrice);
    }

    [Fact]
    public async Task Billing_HostedCheckout_CardHold_And_Release_PersistsReceiptsInMongoDb()
    {
        var dbOptions = new DbContextOptionsBuilder<BillingDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        await using var billingDb = new BillingDbContext(dbOptions);
        await billingDb.Database.EnsureCreatedAsync();

        var mongoClient = new MongoClient(_mongo.GetConnectionString());
        var receiptStore = new MongoReceiptStore(
            mongoClient,
            Options.Create(new MongoDbOptions { DatabaseName = "billing_test", CollectionName = "receipts" }),
            NullLogger<MongoReceiptStore>.Instance);

        var gateway = new DemoPaymentGateway();
        var profileRepo = new UserBillingProfileRepository(billingDb);
        var sessionRepo = new PaymentSessionRepository(billingDb);
        var holdRepo = new DepositHoldRepository(billingDb);
        var publisher = Substitute.For<IBillingEventPublisher>();

        var userId = Guid.NewGuid();
        var lotId = Guid.NewGuid();

        var createSession = new CreateOrGetPaymentSessionCommandHandler(profileRepo, holdRepo, sessionRepo, billingDb);
        var sessionResult = await createSession.Handle(
            new CreateOrGetPaymentSessionCommand(Guid.NewGuid(), lotId, null, userId, DepositHoldRole.Buyer, 50m, "buyer-deposit:test-1"),
            CancellationToken.None);

        Assert.True(sessionResult.IsSuccess);
        Assert.Equal("Pending", sessionResult.Value.Status);

        var webhookHandler = new ProcessCheckoutWebhookCommandHandler(sessionRepo, holdRepo, gateway, receiptStore, publisher, billingDb);
        var webhookRes = await webhookHandler.Handle(
            new ProcessCheckoutWebhookCommand(sessionResult.Value.SessionId, userId, false, "4242424242424242", "12/29", "123", "IVAN"),
            CancellationToken.None);

        Assert.True(webhookRes.IsSuccess);
        Assert.Equal("Authorized", webhookRes.Value.Status);
        Assert.Equal("4242", webhookRes.Value.CardLast4);

        var releaseHandler = new ReleaseDepositCommandHandler(holdRepo, billingDb, gateway, receiptStore);
        var release = await releaseHandler.Handle(
            new ReleaseDepositCommand(lotId, userId, DepositHoldRole.Buyer, "Возврат после торгов", "release-test-1"),
            CancellationToken.None);
        Assert.True(release.IsSuccess);

        var (receipts, total) = await receiptStore.GetByUserIdAsync(userId, 1, 10);
        Assert.Equal(2, total);
        Assert.Contains(receipts, r => r.Type == ReceiptType.Freeze && r.Amount == 50m && r.CardLast4 == "4242");
        Assert.Contains(receipts, r => r.Type == ReceiptType.Release && r.Amount == 50m && r.CardLast4 == "4242");
    }
}
