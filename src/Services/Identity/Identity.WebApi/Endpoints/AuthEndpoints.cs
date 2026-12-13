using BuildingBlocks.Web.Extensions;
using Identity.Application.DTOs;
using Identity.Application.Features.Auth;
using MediatR;

namespace Identity.WebApi.Endpoints;

public sealed record RegisterRequest(string Name, string Surname, string PhoneNumber, string Password);
public sealed record LoginRequest(string PhoneNumber, string Password);
public sealed record AuthResponse(UserProfileDto User, string AccessToken);

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auth").WithTags("Auth");

        group.MapPost("/register", async (
            RegisterRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new RegisterCommand(request.Name, request.Surname, request.PhoneNumber, request.Password),
                cancellationToken);

            return result.ToCreatedHttpResult(_ => "/api/v1/users/me");
        })
        .AllowAnonymous();

        group.MapPost("/login", async (
            LoginRequest request,
            ISender sender,
            HttpResponse httpResponse,
            IHostEnvironment environment,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new LoginCommand(request.PhoneNumber, request.Password),
                cancellationToken);

            if (result.IsFailure)
            {
                return result.ToHttpResult();
            }

            SetAuthCookies(httpResponse, result.Value, environment, configuration);
            return Results.Ok(new AuthResponse(result.Value.User, result.Value.AccessToken));
        })
        .AllowAnonymous();

        group.MapPost("/refresh", async (
            HttpRequest httpRequest,
            HttpResponse httpResponse,
            IHostEnvironment environment,
            IConfiguration configuration,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var refreshToken = httpRequest.Cookies[JwtAuthExtensions.RefreshTokenCookieName] ?? string.Empty;
            var result = await sender.Send(new RefreshSessionCommand(refreshToken), cancellationToken);

            if (result.IsFailure)
            {
                ClearAuthCookies(httpResponse, environment, configuration);
                return result.ToHttpResult();
            }

            SetAuthCookies(httpResponse, result.Value, environment, configuration);
            return Results.Ok(new AuthResponse(result.Value.User, result.Value.AccessToken));
        })
        .AllowAnonymous();

        group.MapPost("/logout", async (
            HttpRequest httpRequest,
            HttpResponse httpResponse,
            IHostEnvironment environment,
            IConfiguration configuration,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var refreshToken = httpRequest.Cookies[JwtAuthExtensions.RefreshTokenCookieName];
            await sender.Send(new LogoutCommand(refreshToken), cancellationToken);

            ClearAuthCookies(httpResponse, environment, configuration);
            return Results.NoContent();
        })
        .AllowAnonymous();

        return app;
    }

    internal static void ClearAuthCookies(HttpResponse response, IHostEnvironment environment, IConfiguration configuration)
    {
        var deleteOptions = CreateCookieOptions(environment, configuration);
        response.Cookies.Delete(JwtAuthExtensions.AccessTokenCookieName, deleteOptions);
        response.Cookies.Delete(JwtAuthExtensions.RefreshTokenCookieName, deleteOptions);
    }

    private static CookieOptions CreateCookieOptions(
        IHostEnvironment environment,
        IConfiguration configuration,
        DateTime? expiresAtUtc = null)
    {
        var configuredSameSite = configuration["AuthCookies:SameSite"];
        var sameSite = Enum.TryParse<SameSiteMode>(configuredSameSite, ignoreCase: true, out var parsed)
            ? parsed
            : SameSiteMode.Lax;

        var secure = !environment.IsDevelopment() || sameSite == SameSiteMode.None;
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = sameSite,
            Path = "/",
            Expires = expiresAtUtc.HasValue ? new DateTimeOffset(expiresAtUtc.Value, TimeSpan.Zero) : null
        };
    }

    private static void SetAuthCookies(
        HttpResponse response,
        AuthResultDto auth,
        IHostEnvironment environment,
        IConfiguration configuration)
    {
        response.Cookies.Append(
            JwtAuthExtensions.AccessTokenCookieName,
            auth.AccessToken,
            CreateCookieOptions(environment, configuration, auth.AccessTokenExpiresAtUtc));

        response.Cookies.Append(
            JwtAuthExtensions.RefreshTokenCookieName,
            auth.RefreshToken,
            CreateCookieOptions(environment, configuration, auth.RefreshTokenExpiresAtUtc));
    }
}
