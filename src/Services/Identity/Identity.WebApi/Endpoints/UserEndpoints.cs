using System.Security.Claims;
using BuildingBlocks.Web.Extensions;
using Identity.Application.Features.Users;
using MediatR;

namespace Identity.WebApi.Endpoints;

public sealed record UpdateProfileRequest(string Name, string Surname, string PhoneNumber);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/users").WithTags("Users").RequireAuthorization();

        group.MapGet("/me", async (
            ClaimsPrincipal principal,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = principal.GetUserId();
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(new GetCurrentUserQuery(userId.Value), cancellationToken);
            return result.ToHttpResult();
        });

        group.MapPut("/me", async (
            UpdateProfileRequest request,
            ClaimsPrincipal principal,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = principal.GetUserId();
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(
                new UpdateProfileCommand(userId.Value, request.Name, request.Surname, request.PhoneNumber),
                cancellationToken);

            return result.ToHttpResult();
        });

        group.MapPut("/me/password", async (
            ChangePasswordRequest request,
            ClaimsPrincipal principal,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = principal.GetUserId();
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(
                new ChangePasswordCommand(userId.Value, request.CurrentPassword, request.NewPassword),
                cancellationToken);

            return result.ToHttpResult();
        });

        return app;
    }
}
