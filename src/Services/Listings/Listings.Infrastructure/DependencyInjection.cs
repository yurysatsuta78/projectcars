using BuildingBlocks.Domain;
using BuildingBlocks.Infrastructure;
using Listings.Domain.Repositories;
using Listings.Infrastructure.Messaging;
using Listings.Infrastructure.Persistence;
using Listings.Infrastructure.Persistence.Repositories;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Listings.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddListingsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

        services.AddDbContext<ListingsDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ListingsDbContext>());
        services.AddScoped<ICarRepository, CarRepository>();
        services.AddScoped<IFavouriteRepository, FavouriteRepository>();
        services.AddScoped<IReferenceReplicaRepository, ReferenceReplicaRepository>();

        services.AddMinioFileStorage(configuration);

        services.AddMassTransit(cfg =>
        {
            cfg.SetKebabCaseEndpointNameFormatter();
            cfg.AddConsumers(typeof(GenerationUpsertedConsumer).Assembly);
            cfg.AddEntityFrameworkOutbox<ListingsDbContext>(o =>
            {
                o.UsePostgres();
                o.UseBusOutbox();
            });
            cfg.AddConfigureEndpointsCallback((context, _, endpointCfg) =>
            {
                endpointCfg.UseEntityFrameworkOutbox<ListingsDbContext>(context);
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

        return services;
    }
}
