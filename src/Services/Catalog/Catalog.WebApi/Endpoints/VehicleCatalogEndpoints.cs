using BuildingBlocks.Web.Extensions;
using Catalog.Application.Features.Brands;
using Catalog.Application.Features.Generations;
using Catalog.Application.Features.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.WebApi.Endpoints;

public sealed record CreateModelRequest(string Name, Guid BrandId);
public sealed record UpdateModelRequest(string Name);

public static class VehicleCatalogEndpoints
{
    public static IEndpointRouteBuilder MapVehicleCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        // Brands
        var brands = app.MapGroup("/api/v1/brands").WithTags("Brands");

        brands.MapGet("/", async (ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetAllBrandsQuery(), ct)).ToHttpResult())
            .AllowAnonymous();

        brands.MapGet("/{brandId:guid}/models", async (Guid brandId, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetModelsQuery(brandId), ct)).ToHttpResult())
            .AllowAnonymous();

        brands.MapPost("/", async (
            [FromForm] string name,
            IFormFile image,
            ISender sender,
            CancellationToken ct) =>
        {
            using var upload = image.ToFileUpload();
            var result = await sender.Send(new CreateBrandCommand(name, upload), ct);
            return result.ToCreatedHttpResult(b => $"/api/v1/brands/{b.Id}");
        })
        .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy)
        .DisableAntiforgery();

        brands.MapPut("/{id:guid}", async (
            Guid id,
            [FromForm] string name,
            IFormFile? image,
            ISender sender,
            CancellationToken ct) =>
        {
            using var upload = image?.ToFileUpload();
            var result = await sender.Send(new UpdateBrandCommand(id, name, upload), ct);
            return result.ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy)
        .DisableAntiforgery();

        brands.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DeleteBrandCommand(id), ct)).ToHttpResult())
            .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        // Models
        var models = app.MapGroup("/api/v1/models").WithTags("Models");

        models.MapGet("/", async (Guid? brandId, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetModelsQuery(brandId), ct)).ToHttpResult())
            .AllowAnonymous();

        models.MapGet("/{modelId:guid}/generations", async (Guid modelId, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetGenerationsQuery(modelId), ct)).ToHttpResult())
            .AllowAnonymous();

        models.MapPost("/", async (CreateModelRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new CreateModelCommand(request.Name, request.BrandId), ct);
            return result.ToCreatedHttpResult(m => $"/api/v1/models/{m.Id}");
        })
        .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        models.MapPut("/{id:guid}", async (Guid id, UpdateModelRequest request, ISender sender, CancellationToken ct) =>
            (await sender.Send(new UpdateModelCommand(id, request.Name), ct)).ToHttpResult())
            .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        models.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DeleteModelCommand(id), ct)).ToHttpResult())
            .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        // Generations
        var generations = app.MapGroup("/api/v1/generations").WithTags("Generations");

        generations.MapGet("/", async (Guid? modelId, ISender sender, CancellationToken ct) =>
            (await sender.Send(new GetGenerationsQuery(modelId), ct)).ToHttpResult())
            .AllowAnonymous();

        generations.MapPost("/", async (
            [FromForm] string name,
            [FromForm] bool restyling,
            [FromForm] int startYear,
            [FromForm] int endYear,
            [FromForm] Guid modelId,
            IFormFile image,
            ISender sender,
            CancellationToken ct) =>
        {
            using var upload = image.ToFileUpload();
            var result = await sender.Send(
                new CreateGenerationCommand(name, restyling, startYear, endYear, modelId, upload),
                ct);
            return result.ToCreatedHttpResult(g => $"/api/v1/generations/{g.Id}");
        })
        .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy)
        .DisableAntiforgery();

        generations.MapPut("/{id:guid}", async (
            Guid id,
            [FromForm] string name,
            [FromForm] bool restyling,
            [FromForm] int startYear,
            [FromForm] int endYear,
            IFormFile? image,
            ISender sender,
            CancellationToken ct) =>
        {
            using var upload = image?.ToFileUpload();
            var result = await sender.Send(
                new UpdateGenerationCommand(id, name, restyling, startYear, endYear, upload),
                ct);
            return result.ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy)
        .DisableAntiforgery();

        generations.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            (await sender.Send(new DeleteGenerationCommand(id), ct)).ToHttpResult())
            .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        return app;
    }
}
