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

            cfg.UsingRabbitMq((context, busCfg) =>
            {
                var host = configuration["RabbitMq:Host"] ?? "rabbitmq";
                var user = configuration["RabbitMq:Username"] ?? "guest";
                var pass = configuration["RabbitMq:Password"] ?? "guest";

                busCfg.Host(host, "/", h =>
                {
                    h.Username(user);
                    h.Password(pass);
                });
                busCfg.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}
