using Auctions.Application;
using Auctions.Infrastructure;
using Auctions.Infrastructure.Persistence;
using Auctions.Infrastructure.Realtime;
using Auctions.WebApi.Endpoints;
using BuildingBlocks.Web.Extensions;
using BuildingBlocks.Web.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);
builder.AddProjectCarsLogging("Auctions");

const long maxUploadBodyBytes = 110L * 1024 * 1024;
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = maxUploadBodyBytes);
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = maxUploadBodyBytes;
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddProjectCarsOpenApi("ProjectCars Auctions API");

builder.Services.AddAuctionsApplication();
builder.Services.AddAuctionsInfrastructure(builder.Configuration);
builder.Services.AddProjectCarsJwtAuth(builder.Configuration);
builder.Services.AddHealthChecks()
    .AddCheck<AuctionsDbHealthCheck>("postgres")
    .AddCheck<AuctionsRedisHealthCheck>("redis");

var app = builder.Build();

if (app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AuctionsDbContext>();
    await db.Database.MigrateAsync();
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseProjectCarsOpenApi("ProjectCars Auctions API");
}

app.UseAuthentication();
app.UseAuthorization();

app.MapProjectCarsHealthChecks("auctions");
app.MapAuctionEndpoints();
app.MapAdminAuctionEndpoints();
app.MapHub<AuctionHub>("/hubs/auctions");

app.Run();

public partial class Program;

file sealed class AuctionsDbHealthCheck(AuctionsDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy("PostgreSQL is reachable.")
            : HealthCheckResult.Unhealthy("PostgreSQL is unreachable.");
}

file sealed class AuctionsRedisHealthCheck(IConnectionMultiplexer redis) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await redis.GetDatabase().PingAsync();
            return HealthCheckResult.Healthy("Redis is reachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Redis is unreachable.", ex);
        }
    }
}
