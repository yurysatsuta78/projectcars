using BuildingBlocks.Web.Extensions;
using BuildingBlocks.Web.Middleware;
using Identity.Application;
using Identity.Infrastructure;
using Identity.Infrastructure.Persistence;
using Identity.WebApi.Endpoints;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddProjectCarsOpenApi("ProjectCars Identity API");

builder.Services.AddIdentityApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddProjectCarsJwtAuth(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    await db.Database.MigrateAsync();

    var hasher = scope.ServiceProvider.GetRequiredService<Identity.Application.Abstractions.IPasswordHasher>();
    var publisher = scope.ServiceProvider.GetRequiredService<Identity.Application.Abstractions.IEventPublisher>();
    await AdminSeeder.SeedAdminAsync(db, hasher, publisher, app.Configuration, app.Logger);
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseProjectCarsOpenApi("ProjectCars Identity API");
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "identity" }))
    .AllowAnonymous();

app.MapAuthEndpoints();
app.MapUserEndpoints();

app.Run();
