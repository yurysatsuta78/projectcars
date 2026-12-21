using Billing.Application.Abstractions;
using Billing.Domain.Repositories;
using Billing.Infrastructure.Messaging;
using Billing.Infrastructure.Payments;
using Billing.Infrastructure.Persistence;
using Billing.Infrastructure.Persistence.Mongo;
using Billing.Infrastructure.Persistence.Repositories;
using BuildingBlocks.Domain;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace Billing.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddBillingInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

        services.AddDbContext<BillingDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<BillingDbContext>());
        services.AddScoped<IUserBillingProfileRepository, UserBillingProfileRepository>();
        services.AddScoped<IPaymentSessionRepository, PaymentSessionRepository>();
        services.AddScoped<IDepositHoldRepository, DepositHoldRepository>();
        services.AddScoped<IBillingEventPublisher, MassTransitBillingEventPublisher>();

        var mongoSection = configuration.GetSection(MongoDbOptions.SectionName);
        services.Configure<MongoDbOptions>(mongoSection);
        var mongoConnectionString = mongoSection["ConnectionString"];
        if (string.IsNullOrWhiteSpace(mongoConnectionString))
        {
            throw new InvalidOperationException("MongoDb:ConnectionString is not configured.");
        }

        services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnectionString));
        services.AddSingleton<MongoReceiptStore>();
        services.AddSingleton<IReceiptStore>(sp => sp.GetRequiredService<MongoReceiptStore>());

        services.AddSingleton<IPaymentGateway, DemoPaymentGateway>();

        services.AddMassTransit(cfg =>
        {
            cfg.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter("billing", includeNamespace: false));
            cfg.AddConsumers(typeof(UserRegisteredConsumer).Assembly);
            cfg.AddEntityFrameworkOutbox<BillingDbContext>(o =>
            {
                o.UsePostgres();
                o.UseBusOutbox();
            });
            cfg.AddConfigureEndpointsCallback((context, _, endpointCfg) =>
            {
                endpointCfg.UseEntityFrameworkOutbox<BillingDbContext>(context);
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
