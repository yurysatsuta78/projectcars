using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Auctions.Application.Features.Bidding;
using Auctions.Application.Features.Lots;
using Auctions.Application.Features.PostAuction;
using Auctions.Application.Features.Questions;
using Auctions.Domain.Repositories;
using Auctions.Domain.ValueObjects;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Web.Extensions;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Auctions.WebApi.Endpoints;

public static class AuctionEndpoints
{
    public sealed record PlaceBidRequest(decimal Amount);
    public sealed record AskQuestionRequest(string QuestionText);
    public sealed record AnswerQuestionRequest(string AnswerText);
    public sealed record ConfirmByCodeRequest(string Code);
    public sealed record CancelDealRequest(string? Reason);

    public static IEndpointRouteBuilder MapAuctionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auctions")
            .WithTags("Auctions");

        group.MapGet("/", async (
            ISender sender,
            [FromQuery] string? tab = "active",
            [FromQuery] Guid? brandId = null,
            [FromQuery] Guid? modelId = null,
            [FromQuery] Guid? generationId = null,
            [FromQuery] Guid? regionId = null,
            [FromQuery] Guid? cityId = null,
            [FromQuery] int? minYear = null,
            [FromQuery] int? maxYear = null,
            [FromQuery] decimal? minCurrentPrice = null,
            [FromQuery] decimal? maxCurrentPrice = null,
            [FromQuery] int? maxMileage = null,
            [FromQuery] double? minEngineVolume = null,
            [FromQuery] double? maxEngineVolume = null,
            [FromQuery] string? transmissionType = null,
            [FromQuery] string? bodyType = null,
            [FromQuery] string? engineType = null,
            [FromQuery] string? driveTrain = null,
            [FromQuery] string? color = null,
            [FromQuery] string? carState = null,
            [FromQuery] string? options = null,
            [FromQuery] bool? noReserveOnly = null,
            [FromQuery] bool? vinVerifiedOnly = null,
            [FromQuery] string? search = null,
            [FromQuery] string? sortBy = "ending_soon",
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 12,
            CancellationToken cancellationToken = default) =>
        {
            var requiredOptions = string.IsNullOrWhiteSpace(options)
                ? null
                : options.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var filter = new AuctionLotFilter(
                Tab: tab,
                BrandId: brandId,
                ModelId: modelId,
                GenerationId: generationId,
                RegionId: regionId,
                CityId: cityId,
                MinYear: minYear,
                MaxYear: maxYear,
                MinCurrentPrice: minCurrentPrice,
                MaxCurrentPrice: maxCurrentPrice,
                MaxMileage: maxMileage,
                MinEngineVolume: minEngineVolume,
                MaxEngineVolume: maxEngineVolume,
                TransmissionType: transmissionType,
                BodyType: bodyType,
                EngineType: engineType,
                DriveTrain: driveTrain,
                Color: color,
                CarState: carState,
                RequiredOptions: requiredOptions,
                NoReserveOnly: noReserveOnly,
                VinVerifiedOnly: vinVerifiedOnly,
                Search: search,
                SortBy: sortBy,
                Page: page,
                PageSize: pageSize);

            var result = await sender.Send(new GetAuctionLotsQuery(filter), cancellationToken);
            return result.ToHttpResult();
        })
        .WithName("GetAuctionLots");

        group.MapGet("/my-lots", async (
            ClaimsPrincipal user,
            ISender sender,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var filter = new AuctionLotFilter(
                Tab: "all",
                SortBy: "newest",
                SellerId: userId.Value,
                Page: page,
                PageSize: pageSize);

            var result = await sender.Send(new GetAuctionLotsQuery(filter), cancellationToken);
            return result.ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .WithName("GetMyAuctionLots");

        group.MapGet("/my-bids", async (
            ClaimsPrincipal user,
            ISender sender,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var filter = new AuctionLotFilter(
                Tab: "all",
                SortBy: "newest",
                BidderId: userId.Value,
                Page: page,
                PageSize: pageSize);

            var result = await sender.Send(new GetAuctionLotsQuery(filter), cancellationToken);
            return result.ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .WithName("GetMyAuctionBids");

        group.MapGet("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new GetAuctionLotByIdQuery(id, user.GetUserId(), user.IsAdmin()),
                cancellationToken);
            return result.ToHttpResult();
        })
        .WithName("GetAuctionLotById");

        group.MapPost("/", async (
            HttpRequest httpRequest,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            if (!httpRequest.HasFormContentType)
            {
                return Results.BadRequest(new { detail = "Ожидается multipart/form-data запрос." });
            }

            var form = await httpRequest.ReadFormAsync(cancellationToken);

            if (!Guid.TryParse(form["generationId"], out var generationId) ||
                !Guid.TryParse(form["cityId"], out var cityId) ||
                !int.TryParse(form["prodYear"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var prodYear) ||
                !int.TryParse(form["mileage"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var mileage) ||
                !double.TryParse(form["engineVolume"], NumberStyles.Float, CultureInfo.InvariantCulture, out var engineVolume) ||
                !int.TryParse(form["enginePower"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var enginePower) ||
                !decimal.TryParse(form["startPrice"], NumberStyles.Number, CultureInfo.InvariantCulture, out var startPrice) ||
                !decimal.TryParse(form["bidStep"], NumberStyles.Number, CultureInfo.InvariantCulture, out var bidStep) ||
                !int.TryParse(form["durationHours"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var durationHours))
            {
                return Results.BadRequest(new { detail = "Некорректные числовые поля или идентификаторы в заявке." });
            }

            decimal? reservePrice = null;
            if (!string.IsNullOrWhiteSpace(form["reservePrice"]) &&
                decimal.TryParse(form["reservePrice"], NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedReserve))
            {
                reservePrice = parsedReserve;
            }

            DateTime? requestedStartsAtUtc = null;
            if (!string.IsNullOrWhiteSpace(form["requestedStartsAtUtc"]) &&
                DateTime.TryParse(form["requestedStartsAtUtc"], CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsedStart))
            {
                requestedStartsAtUtc = parsedStart;
            }

            AuctionCarOptions? parsedOptions = null;
            if (!string.IsNullOrWhiteSpace(form["options"]))
            {
                try
                {
                    parsedOptions = JsonSerializer.Deserialize<AuctionCarOptions>(
                        form["options"].ToString(),
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                }
                catch
                {
                    parsedOptions = new AuctionCarOptions();
                }
            }

            var galleryFiles = form.Files.GetFiles("images");
            var uploads = galleryFiles.Select(f => f.ToFileUpload()).ToList();
            var vinPlateFormFile = form.Files.GetFile("vinPlateImage");
            var vinPlateUpload = vinPlateFormFile?.ToFileUpload();

            try
            {
                var command = new CreateAuctionLotCommand(
                    SellerId: userId.Value,
                    GenerationId: generationId,
                    CityId: cityId,
                    ProdYear: prodYear,
                    Mileage: mileage,
                    EngineVolume: engineVolume,
                    EnginePower: enginePower,
                    EngineType: form["engineType"].ToString(),
                    TransmissionType: form["transmissionType"].ToString(),
                    DriveTrain: form["driveTrain"].ToString(),
                    BodyType: form["bodyType"].ToString(),
                    Color: form["color"].ToString(),
                    InteriorColor: form["interiorColor"].ToString(),
                    InteriorMaterial: form["interiorMaterial"].ToString(),
                    CarState: form["carState"].ToString(),
                    RegistrationCountry: form["registrationCountry"].ToString(),
                    Description: form["description"].ToString(),
                    Vin: string.IsNullOrWhiteSpace(form["vin"]) ? null : form["vin"].ToString(),
                    StartPrice: startPrice,
                    BidStep: bidStep,
                    ReservePrice: reservePrice,
                    DurationHours: durationHours,
                    RequestedStartsAtUtc: requestedStartsAtUtc,
                    Images: uploads,
                    VinPlateImage: vinPlateUpload,
                    Options: parsedOptions);

                var result = await sender.Send(command, cancellationToken);
                return result.ToCreatedHttpResult(id => $"/api/v1/auctions/{id}");
            }
            finally
            {
                foreach (var u in uploads) u.Dispose();
                vinPlateUpload?.Dispose();
            }
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .DisableAntiforgery()
        .WithName("CreateAuctionLot");

        group.MapPost("/{id:guid}/bids", async (
            Guid id,
            [FromBody] PlaceBidRequest request,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var result = await sender.Send(new PlaceBidCommand(id, userId.Value, request.Amount), cancellationToken);
            return result.ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .WithName("PlaceAuctionBid");

        group.MapPost("/{id:guid}/questions", async (
            Guid id,
            [FromBody] AskQuestionRequest request,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var result = await sender.Send(new AskQuestionCommand(id, userId.Value, request.QuestionText), cancellationToken);
            return result.ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .WithName("AskAuctionQuestion");

        group.MapPost("/{id:guid}/questions/{questionId:guid}/answer", async (
            Guid id,
            Guid questionId,
            [FromBody] AnswerQuestionRequest request,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var result = await sender.Send(
                new AnswerQuestionCommand(id, questionId, userId.Value, request.AnswerText),
                cancellationToken);
            return result.ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .WithName("AnswerAuctionQuestion");

        group.MapPost("/{id:guid}/accept-highest-bid", async (
            Guid id,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var result = await sender.Send(new AcceptHighestBidCommand(id, userId.Value), cancellationToken);
            return result.ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .WithName("AcceptHighestBid");

        group.MapPost("/{id:guid}/reject-highest-bid", async (
            Guid id,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var result = await sender.Send(new RejectHighestBidCommand(id, userId.Value), cancellationToken);
            return result.ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .WithName("RejectHighestBid");

        group.MapPost("/{id:guid}/confirm-by-code", async (
            Guid id,
            [FromBody] ConfirmByCodeRequest request,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var result = await sender.Send(new ConfirmDealByCodeCommand(id, userId.Value, request.Code), cancellationToken);
            return result.ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .WithName("ConfirmDealByCode");

        group.MapPost("/{id:guid}/confirm", async (
            Guid id,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var result = await sender.Send(new ConfirmDealCommand(id, userId.Value), cancellationToken);
            return result.ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .WithName("ConfirmDeal");

        group.MapPost("/{id:guid}/cancel", async (
            Guid id,
            [FromBody] CancelDealRequest? request,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var result = await sender.Send(new CancelDealCommand(id, userId.Value, request?.Reason), cancellationToken);
            return result.ToHttpResult();
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .WithName("CancelDeal");

        group.MapPost("/{id:guid}/dispute", async (
            Guid id,
            HttpRequest httpRequest,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            if (!httpRequest.HasFormContentType)
            {
                return Results.BadRequest(new { detail = "Ожидается multipart/form-data запрос." });
            }

            var form = await httpRequest.ReadFormAsync(cancellationToken);
            var reason = form["reason"].ToString();
            var uploads = form.Files.GetFiles("evidenceImages").Select(f => f.ToFileUpload()).ToList();

            try
            {
                var result = await sender.Send(new OpenDisputeCommand(id, userId.Value, reason, uploads), cancellationToken);
                return result.ToHttpResult();
            }
            finally
            {
                foreach (var u in uploads) u.Dispose();
            }
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .DisableAntiforgery()
        .WithName("OpenAuctionDispute");

        group.MapPost("/{id:guid}/dispute/respond", async (
            Guid id,
            HttpRequest httpRequest,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            if (!httpRequest.HasFormContentType)
            {
                return Results.BadRequest(new { detail = "Ожидается multipart/form-data запрос." });
            }

            var form = await httpRequest.ReadFormAsync(cancellationToken);
            var response = form["response"].ToString();
            var uploads = form.Files.GetFiles("evidenceImages").Select(f => f.ToFileUpload()).ToList();

            try
            {
                var result = await sender.Send(new RespondToDisputeCommand(id, userId.Value, response, uploads), cancellationToken);
                return result.ToHttpResult();
            }
            finally
            {
                foreach (var u in uploads) u.Dispose();
            }
        })
        .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy)
        .DisableAntiforgery()
        .WithName("RespondToAuctionDispute");

        return app;
    }
}
