using System.Security.Claims;
using Auctions.Application.Features.Admin;
using Auctions.Application.Features.Lots;
using Auctions.Domain.Enums;
using Auctions.Domain.Repositories;
using BuildingBlocks.Web.Extensions;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Auctions.WebApi.Endpoints;

public static class AdminAuctionEndpoints
{
    public sealed record ApproveLotRequest(
        bool StartImmediately = true,
        DateTime? ScheduledStartsAtUtc = null,
        bool IsVinVerified = false,
        string? Comment = null);

    public sealed record RejectLotRequest(string Reason);

    public sealed record ResolveDisputeRequest(
        DisputeResolution Resolution,
        string Comment,
        int? BanDays = null);

    public sealed record UpdateBanRequest(
        DateTime? BannedUntilUtc,
        string? Reason = null);

    public static IEndpointRouteBuilder MapAdminAuctionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/admin/auctions")
            .WithTags("Admin Auctions")
            .RequireAuthorization(JwtAuthExtensions.RequireAdminPolicy);

        group.MapGet("/", async (
            ISender sender,
            [FromQuery] string? tab = "pending_moderation",
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default) =>
        {
            var filter = new AuctionLotFilter(
                Tab: tab,
                SortBy: "newest",
                Page: page,
                PageSize: pageSize);

            var result = await sender.Send(new GetAuctionLotsQuery(filter), cancellationToken);
            return result.ToHttpResult();
        })
        .WithName("AdminGetAuctionLots");

        group.MapPost("/{id:guid}/approve", async (
            Guid id,
            [FromBody] ApproveLotRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ApproveAuctionLotCommand(
                    id,
                    request.StartImmediately,
                    request.ScheduledStartsAtUtc,
                    request.IsVinVerified,
                    request.Comment),
                cancellationToken);

            return result.ToHttpResult();
        })
        .WithName("AdminApproveAuctionLot");

        group.MapPost("/{id:guid}/reject", async (
            Guid id,
            [FromBody] RejectLotRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new RejectAuctionLotCommand(id, request.Reason), cancellationToken);
            return result.ToHttpResult();
        })
        .WithName("AdminRejectAuctionLot");

        group.MapPost("/{id:guid}/resolve-dispute", async (
            Guid id,
            [FromBody] ResolveDisputeRequest request,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var adminId = user.GetUserId();
            if (adminId is null) return Results.Unauthorized();

            var result = await sender.Send(
                new ResolveDisputeCommand(id, adminId.Value, request.Resolution, request.Comment, request.BanDays),
                cancellationToken);

            return result.ToHttpResult();
        })
        .WithName("AdminResolveAuctionDispute");

        group.MapGet("/banned-users", async (
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetBannedUsersQuery(), cancellationToken);
            return result.ToHttpResult();
        })
        .WithName("AdminGetBannedAuctionUsers");

        group.MapPut("/users/{userId:guid}/ban", async (
            Guid userId,
            [FromBody] UpdateBanRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new UpdateUserAuctionBanCommand(userId, request.BannedUntilUtc, request.Reason),
                cancellationToken);

            return result.ToHttpResult();
        })
        .WithName("AdminUpdateUserAuctionBan");

        return app;
    }
}
