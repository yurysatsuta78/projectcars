using BuildingBlocks.Web.Extensions;
using Catalog.Application.Features.Locations;
using MediatR;

namespace Catalog.WebApi.Endpoints;

public sealed record CreateRegionRequest(string Name);
public sealed record UpdateRegionRequest(string Name);
public sealed record CreateCityRequest(string Name, Guid RegionId);
public sealed record UpdateCityRequest(string Name, Guid RegionId);

public static class LocationEndpoints
{
    public static IEndpointRouteBuilder MapLocationEndpoints(this IEndpointRouteBuilder app)
    {
        var regions = app.MapGroup("/api/v1/regions").WithTags("Regions");

        regions.MapGet("/", async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetAllRegionsQuery(), ct)).ToHttpResult())
            .AllowAnonymous();

        regions.MapGet("/{regionId:guid}/cities", async (Guid regionId, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetCitiesQuery(regionId), ct)).ToHttpResult())
            .AllowAnonymous();

        regions.MapPost("/", async (CreateRegionRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new CreateRegionCommand(request.Name), ct);
            return result.ToCreatedHttpResult(r => $"/api/v1/regions/{r.Id}");
        })
        .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        regions.MapPut("/{id:guid}", async (Guid id, UpdateRegionRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new UpdateRegionCommand(id, request.Name), ct)).ToHttpResult())
            .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        regions.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DeleteRegionCommand(id), ct)).ToHttpResult())
            .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        var cities = app.MapGroup("/api/v1/cities").WithTags("Cities");

        cities.MapGet("/", async (Guid? regionId, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetCitiesQuery(regionId), ct)).ToHttpResult())
            .AllowAnonymous();

        cities.MapPost("/", async (CreateCityRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new CreateCityCommand(request.Name, request.RegionId), ct);
            return result.ToCreatedHttpResult(c => $"/api/v1/cities/{c.Id}");
        })
        .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        cities.MapPut("/{id:guid}", async (Guid id, UpdateCityRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new UpdateCityCommand(id, request.Name, request.RegionId), ct)).ToHttpResult())
            .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        cities.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DeleteCityCommand(id), ct)).ToHttpResult())
            .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        return app;
    }
}
