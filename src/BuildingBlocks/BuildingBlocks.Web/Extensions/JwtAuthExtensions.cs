using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace BuildingBlocks.Web.Extensions;

public static class JwtAuthExtensions
{
    public const string AccessTokenCookieName = "projectcars_access";
    public const string RefreshTokenCookieName = "projectcars_refresh";

    public const string RequireAdminPolicy = "RequireAdminRole";
    public const string RequireUserPolicy = "RequireUserRole";

    public static IServiceCollection AddProjectCarsJwtAuth(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var secretKey = configuration["JwtOptions:SecretKey"]
            ?? throw new InvalidOperationException("JwtOptions:SecretKey is not configured.");
        if (Encoding.UTF8.GetByteCount(secretKey) < 32)
        {
            throw new InvalidOperationException("JwtOptions:SecretKey must be at least 32 bytes long for HS256.");
        }
        var issuer = configuration["JwtOptions:Issuer"];
        var audience = configuration["JwtOptions:Audience"];

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = !string.IsNullOrWhiteSpace(issuer),
                    ValidIssuer = issuer,
                    ValidateAudience = !string.IsNullOrWhiteSpace(audience),
                    ValidAudience = audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                    ClockSkew = TimeSpan.FromSeconds(30)
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var authHeader = context.Request.Headers.Authorization.ToString();
                        if (!authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) &&
                            string.IsNullOrEmpty(context.Token))
                        {
                            var accessToken = context.Request.Query["access_token"];
                            if (!string.IsNullOrEmpty(accessToken) &&
                                context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                            {
                                context.Token = accessToken;
                            }
                            else if (context.Request.Cookies.TryGetValue(AccessTokenCookieName, out var cookieToken))
                            {
                                context.Token = cookieToken;
                            }
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(RequireAdminPolicy, policy => policy.RequireRole("Admin"))
            .AddPolicy(RequireUserPolicy, policy => policy.RequireRole("User", "Admin"));

        return services;
    }
}
