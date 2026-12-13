using BuildingBlocks.Web.Extensions;
using BuildingBlocks.Web.Middleware;
using Identity.Application;
using Identity.Infrastructure;
using Identity.Infrastructure.Persistence;
using Identity.WebApi.Endpoints;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.AddProjectCarsLogging("Identity");

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddProjectCarsOpenApi("ProjectCars Identity API");

builder.Services.AddIdentityApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddProjectCarsJwtAuth(builder.Configuration);
builder.Services.AddHealthChecks()
    .AddCheck<IdentityDbHealthCheck>("postgres");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    if (app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true))
    {
        await db.Database.MigrateAsync();
    }

    var hasher = scope.ServiceProvider.GetRequiredService<Identity.Application.Abstractions.IPasswordHasher>();
    var publisher = scope.ServiceProvider.GetRequiredService<Identity.Application.Abstractions.IEventPublisher>();
    await AdminSeeder.SeedAdminAsync(db, hasher, publisher, app.Configuration, app.Logger);
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseProjectCarsOpenApi("ProjectCars Identity API");
}

app.UseAuthentication();
app.UseAuthorization();

app.MapProjectCarsHealthChecks("identity");

app.MapAuthEndpoints();
app.MapUserEndpoints();

app.Run();

file sealed class IdentityDbHealthCheck(IdentityDbContext db) : Microsoft.Extensions.Diagnostics.HealthChecks.IHealthCheck
{
    public async Task<Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult> CheckHealthAsync(
        Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckContext context,
        CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy("PostgreSQL is reachable.")
            : Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Unhealthy("PostgreSQL is unreachable.");
}
