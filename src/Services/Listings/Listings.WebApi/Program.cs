using BuildingBlocks.Web.Extensions;
using BuildingBlocks.Web.Middleware;
using Listings.Application;
using Listings.Infrastructure;
using Listings.Infrastructure.Persistence;
using Listings.WebApi.Endpoints;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddProjectCarsOpenApi("ProjectCars Listings API");

builder.Services.AddListingsApplication();
builder.Services.AddListingsInfrastructure(builder.Configuration);
builder.Services.AddProjectCarsJwtAuth(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ListingsDbContext>();
    await db.Database.MigrateAsync();
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseProjectCarsOpenApi("ProjectCars Listings API");
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "listings" }))
    .AllowAnonymous();

app.MapCarsEndpoints();
app.MapFavouritesEndpoints();

app.Run();
