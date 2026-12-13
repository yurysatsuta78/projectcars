using System.Security.Claims;
using BuildingBlocks.Web.Extensions;
using Identity.Application.Features.Users;
using Identity.Domain.Enums;
using MediatR;

namespace Identity.WebApi.Endpoints;

public sealed record UpdateProfileRequest(string Name, string Surname, string PhoneNumber);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record UpdateUserRolesRequest(IReadOnlyList<RoleType> Roles);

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
            HttpResponse httpResponse,
            IHostEnvironment environment,
            IConfiguration configuration,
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

            if (result.IsSuccess)
            {
                AuthEndpoints.ClearAuthCookies(httpResponse, environment, configuration);
            }

            return result.ToHttpResult();
        });

        var adminGroup = app.MapGroup("/api/v1/admin/users")
            .WithTags("Admin Users")
            .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        adminGroup.MapGet("/", async (int? page, int? pageSize, ISender sender, CancellationToken cancellationToken) =>
            (await sender.Send(new GetUsersAdminQuery(page ?? 1, pageSize ?? 20), cancellationToken)).ToHttpResult());

        adminGroup.MapPut("/{id:guid}/roles", async (
            Guid id,
            UpdateUserRolesRequest request,
            ClaimsPrincipal principal,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var actorId = principal.GetUserId();
            if (actorId is null)
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(new UpdateUserRolesCommand(id, actorId.Value, request.Roles), cancellationToken);
            return result.ToHttpResult();
        });

        return app;
    }
}
