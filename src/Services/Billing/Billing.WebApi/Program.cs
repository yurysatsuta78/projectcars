using Billing.Application;
using Billing.Infrastructure;
using Billing.Infrastructure.Persistence;
using Billing.Infrastructure.Persistence.Mongo;
using Billing.WebApi.Endpoints;
using BuildingBlocks.Web.Extensions;
using BuildingBlocks.Web.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.AddProjectCarsLogging("Billing");

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddProjectCarsOpenApi("ProjectCars Billing API");

builder.Services.AddBillingApplication();
builder.Services.AddBillingInfrastructure(builder.Configuration);
builder.Services.AddProjectCarsJwtAuth(builder.Configuration);
builder.Services.AddHealthChecks()
    .AddCheck<BillingDbHealthCheck>("postgres")
    .AddCheck<BillingMongoHealthCheck>("mongodb");

var app = builder.Build();

if (app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
    await db.Database.MigrateAsync();
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseProjectCarsOpenApi("ProjectCars Billing API");
}

app.UseAuthentication();
app.UseAuthorization();

app.MapProjectCarsHealthChecks("billing");
app.MapBillingEndpoints();

app.Run();

public partial class Program;

file sealed class BillingDbHealthCheck(BillingDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy("PostgreSQL is reachable.")
            : HealthCheckResult.Unhealthy("PostgreSQL is unreachable.");
}

file sealed class BillingMongoHealthCheck(MongoReceiptStore receiptStore) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default) =>
        await receiptStore.PingAsync(cancellationToken)
            ? HealthCheckResult.Healthy("MongoDB is reachable.")
            : HealthCheckResult.Unhealthy("MongoDB is unreachable.");
}
