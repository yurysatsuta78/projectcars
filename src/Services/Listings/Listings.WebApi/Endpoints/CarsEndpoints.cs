using System.Security.Claims;
using System.Text.Json;
using BuildingBlocks.Web.Extensions;
using Listings.Application.Features.Cars;
using Listings.Domain.Enums;
using Listings.Domain.Repositories;
using Listings.Domain.ValueObjects;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Listings.WebApi.Endpoints;

public sealed record CreateCarPayload(
    decimal Price,
    double EngineVolume,
    string TransmissionType,
    string BodyType,
    string EngineType,
    string DriveTrain,
    int EnginePower,
    int Mileage,
    int ProdYear,
    string Color,
    string InteriorColor,
    string InteriorMaterial,
    string Description,
    string CarState,
    string RegistrationCountry,
    CarOptions? Options,
    Guid GenerationId,
    Guid CityId);

public sealed record UpdateCarRequest(
    decimal Price,
    double EngineVolume,
    string TransmissionType,
    string BodyType,
    string EngineType,
    string DriveTrain,
    int EnginePower,
    int Mileage,
    int ProdYear,
    string Color,
    string InteriorColor,
    string InteriorMaterial,
    string Description,
    string CarState,
    string RegistrationCountry,
    CarOptions? Options,
    Guid CityId);

public static class CarsEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static IEndpointRouteBuilder MapCarsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/cars").WithTags("Cars");

        group.MapGet("/count", async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetActiveCarsCountQuery(), ct)).ToHttpResult())
            .AllowAnonymous();

        group.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetCarByIdQuery(id, principal.GetUserId(), principal.IsAdmin()), ct)).ToHttpResult())
            .AllowAnonymous();

        group.MapPost("/search", async (CarSearchCriteria criteria, ISender sender, CancellationToken ct) =>
            (await sender.Send(new SearchCarsQuery(criteria), ct)).ToHttpResult())
            .AllowAnonymous();

        group.MapGet("/my", async (int? page, int? pageSize, ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            return (await sender.Send(new GetMyCarsQuery(userId.Value, page ?? 1, pageSize ?? 20), ct)).ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy);

        group.MapPost("/", async (
            CreateCarPayload payload,
            ClaimsPrincipal principal,
            ISender sender,
            CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var command = new CreateCarCommand(
                payload.Price,
                payload.EngineVolume,
                payload.TransmissionType,
                payload.BodyType,
                payload.EngineType,
                payload.DriveTrain,
                payload.EnginePower,
                payload.Mileage,
                payload.ProdYear,
                payload.Color,
                payload.InteriorColor,
                payload.InteriorMaterial,
                payload.Description,
                payload.CarState,
                payload.RegistrationCountry,
                payload.Options ?? new CarOptions(),
                payload.GenerationId,
                payload.CityId,
                userId.Value,
                principal.FindFirst("name")?.Value ?? string.Empty,
                principal.FindFirst("surname")?.Value ?? string.Empty,
                principal.FindFirst("phoneNumber")?.Value ?? string.Empty,
                []);

            var result = await sender.Send(command, ct);
            return result.ToCreatedHttpResult(c => $"/api/v1/cars/{c.Id}");
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy);

        group.MapPost("/with-images", async (
            [FromForm] string data,
            IFormFileCollection images,
            ClaimsPrincipal principal,
            ISender sender,
            CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            if (images.Count == 0)
            {
                return Results.Problem(
                    title: "Validation Error",
                    detail: "Provide at least 1 image when using /with-images.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            CreateCarPayload? payload;
            try
            {
                payload = JsonSerializer.Deserialize<CreateCarPayload>(data, JsonOptions);
            }
            catch (JsonException ex)
            {
                return Results.Problem(
                    title: "Invalid JSON",
                    detail: $"Invalid JSON in 'data' form field: {ex.Message}",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            if (payload is null)
            {
                return Results.Problem(
                    title: "Invalid JSON",
                    detail: "Payload in 'data' form field cannot be null.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var uploads = images.Select(f => f.ToFileUpload()).ToArray();
            try
            {
                var command = new CreateCarCommand(
                    payload.Price,
                    payload.EngineVolume,
                    payload.TransmissionType,
                    payload.BodyType,
                    payload.EngineType,
                    payload.DriveTrain,
                    payload.EnginePower,
                    payload.Mileage,
                    payload.ProdYear,
                    payload.Color,
                    payload.InteriorColor,
                    payload.InteriorMaterial,
                    payload.Description,
                    payload.CarState,
                    payload.RegistrationCountry,
                    payload.Options ?? new CarOptions(),
                    payload.GenerationId,
                    payload.CityId,
                    userId.Value,
                    principal.FindFirst("name")?.Value ?? string.Empty,
                    principal.FindFirst("surname")?.Value ?? string.Empty,
                    principal.FindFirst("phoneNumber")?.Value ?? string.Empty,
                    uploads);

                var result = await sender.Send(command, ct);
                return result.ToCreatedHttpResult(c => $"/api/v1/cars/{c.Id}");
            }
            finally
            {
                foreach (var upload in uploads)
                {
                    upload.Dispose();
                }
            }
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .DisableAntiforgery();

        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateCarRequest request,
            ClaimsPrincipal principal,
            ISender sender,
            CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var command = new UpdateCarCommand(
                id,
                userId.Value,
                principal.IsAdmin(),
                request.Price,
                request.EngineVolume,
                request.TransmissionType,
                request.BodyType,
                request.EngineType,
                request.DriveTrain,
                request.EnginePower,
                request.Mileage,
                request.ProdYear,
                request.Color,
                request.InteriorColor,
                request.InteriorMaterial,
                request.Description,
                request.CarState,
                request.RegistrationCountry,
                request.Options ?? new CarOptions(),
                request.CityId);

            return (await sender.Send(command, ct)).ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy);

        group.MapPatch("/{id:guid}/hide", async (Guid id, ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            return (await sender.Send(
                new ChangeCarStatusCommand(id, userId.Value, principal.IsAdmin(), CarStatus.Hidden), ct)).ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy);

        group.MapPatch("/{id:guid}/unhide", async (Guid id, ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            return (await sender.Send(
                new ChangeCarStatusCommand(id, userId.Value, principal.IsAdmin(), CarStatus.Active), ct)).ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy);

        group.MapPatch("/{id:guid}/sold", async (Guid id, ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            return (await sender.Send(
                new ChangeCarStatusCommand(id, userId.Value, principal.IsAdmin(), CarStatus.Sold), ct)).ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy);

        group.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            return (await sender.Send(new DeleteCarCommand(id, userId.Value, principal.IsAdmin()), ct)).ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy);

        group.MapPost("/{id:guid}/images", async (
            Guid id,
            IFormFileCollection images,
            ClaimsPrincipal principal,
            ISender sender,
            CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var uploads = images.Select(f => f.ToFileUpload()).ToArray();
            try
            {
                return (await sender.Send(new AddCarImagesCommand(id, userId.Value, principal.IsAdmin(), uploads), ct)).ToHttpResult();
            }
            finally
            {
                foreach (var upload in uploads)
                {
                    upload.Dispose();
                }
            }
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .DisableAntiforgery();

        group.MapDelete("/{id:guid}/images/{imageId:guid}", async (
            Guid id,
            Guid imageId,
            ClaimsPrincipal principal,
            ISender sender,
            CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            return (await sender.Send(new RemoveCarImageCommand(id, imageId, userId.Value, principal.IsAdmin()), ct)).ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy);

        group.MapPatch("/{id:guid}/images/{imageId:guid}/main", async (
            Guid id,
            Guid imageId,
            ClaimsPrincipal principal,
            ISender sender,
            CancellationToken ct) =>
        {
            var userId = principal.GetUserId();
            if (userId is null) return Results.Unauthorized();

            return (await sender.Send(new SetMainCarImageCommand(id, imageId, userId.Value, principal.IsAdmin()), ct)).ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy);

        var adminGroup = app.MapGroup("/api/v1/admin/cars")
            .WithTags("Admin Moderation")
            .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        adminGroup.MapGet("/", async (CarStatus? status, int? page, int? pageSize, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetAllCarsAdminQuery(status, page ?? 1, pageSize ?? 20), ct)).ToHttpResult());

        return app;
    }
}
