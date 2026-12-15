using System.Security.Claims;
using BuildingBlocks.Web.Extensions;
using Listings.Application.Features.Favourites;
using MediatR;

namespace Listings.WebApi.Endpoints;

public static class FavouritesEndpoints
{
    public static IEndpointRouteBuilder MapFavouritesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/favourites")
            .WithTags("Favourites")
            .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy);

        group.MapGet("/", async (int? page, int? pageSize, ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            return (await sender.Send(new GetUserFavouritesQuery(userId.Value, page ?? 1, pageSize ?? 20), ct)).ToHttpResult();
        });

        group.MapGet("/ids", async (ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            return (await sender.Send(new GetUserFavouriteIdsQuery(userId.Value), ct)).ToHttpResult();
        });

        group.MapPost("/{carId:guid}", async (Guid carId, ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            return (await sender.Send(new AddFavouriteCommand(userId.Value, carId), ct)).ToHttpResult();
        });

        group.MapDelete("/{carId:guid}", async (Guid carId, ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            return (await sender.Send(new RemoveFavouriteCommand(userId.Value, carId), ct)).ToHttpResult();
        });

        return app;
    }
}
