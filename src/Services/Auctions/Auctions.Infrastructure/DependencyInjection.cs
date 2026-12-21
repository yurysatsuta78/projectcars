using Auctions.Application.Abstractions;
using Auctions.Domain.Repositories;
using Auctions.Infrastructure.BackgroundJobs;
using Auctions.Infrastructure.Locking;
using Auctions.Infrastructure.Messaging;
using Auctions.Infrastructure.Persistence;
using Auctions.Infrastructure.Persistence.Repositories;
using Auctions.Infrastructure.Realtime;
using BuildingBlocks.Domain;
using BuildingBlocks.Infrastructure;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Auctions.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAuctionsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

        services.AddDbContext<AuctionsDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AuctionsDbContext>());
        services.AddScoped<IAuctionLotRepository, AuctionLotRepository>();
        services.AddScoped<IBidderLotDepositRepository, BidderLotDepositRepository>();
        services.AddScoped<IAuctionReferenceRepository, AuctionReferenceRepository>();

        services.AddMinioFileStorage(configuration);

        var redisConnectionString = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("ConnectionStrings:Redis is not configured.");

        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnectionString));
        services.AddSingleton<IDistributedLockService, RedisDistributedLockService>();

        services.AddSignalR()
            .AddStackExchangeRedis(redisConnectionString, options =>
            {
                options.Configuration.ChannelPrefix = RedisChannel.Literal("projectcars-auctions");
            });

        services.AddScoped<IAuctionRealtimeNotifier, SignalRAuctionRealtimeNotifier>();
        services.AddScoped<IAuctionEventPublisher, MassTransitAuctionEventPublisher>();

        services.AddMassTransit(cfg =>
        {
            cfg.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter("auctions", includeNamespace: false));
            cfg.AddConsumers(typeof(DepositFrozenConsumer).Assembly);
            cfg.AddEntityFrameworkOutbox<AuctionsDbContext>(o =>
            {
                o.UsePostgres();
                o.UseBusOutbox();
            });
            cfg.AddConfigureEndpointsCallback((context, _, endpointCfg) =>
            {
                endpointCfg.UseEntityFrameworkOutbox<AuctionsDbContext>(context);
            });

            cfg.UsingRabbitMq((context, busCfg) =>
            {
                var host = configuration["RabbitMq:Host"];
                var user = configuration["RabbitMq:Username"];
                var pass = configuration["RabbitMq:Password"];
                if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
                {
                    throw new InvalidOperationException("RabbitMq:Host, RabbitMq:Username, and RabbitMq:Password must be configured.");
                }

                busCfg.Host(host, "/", h =>
                {
                    h.Username(user);
                    h.Password(pass);
                });
                busCfg.UseMessageRetry(r => r.Exponential(
                    retryLimit: 5,
                    minInterval: TimeSpan.FromSeconds(1),
                    maxInterval: TimeSpan.FromSeconds(30),
                    intervalDelta: TimeSpan.FromSeconds(2)));
                busCfg.ConfigureEndpoints(context);
            });
        });

        services.AddHostedService<AuctionLifecycleWorker>();

        return services;
    }
}
