using System.Security.Claims;
using Billing.Application.Features.Checkout;
using Billing.Application.Features.Overview;
using Billing.Application.Features.Transactions;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using BuildingBlocks.Web.Extensions;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Billing.WebApi.Endpoints;

public static class BillingEndpoints
{
    public sealed record CreateSessionRequest(
        Guid LotId,
        Guid? BidId,
        DepositHoldRole Role);

    public sealed record CheckoutWebhookRequest(
        Guid SessionId,
        bool Cancelled = false,
        string? CardNumber = null,
        string? Expiry = null,
        string? Cvc = null,
        string? CardHolder = null);

    public static IEndpointRouteBuilder MapBillingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/billing")
            .WithTags("Billing")
            .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy);

        group.MapGet("/overview", async (
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var result = await sender.Send(new GetBillingOverviewQuery(userId.Value), cancellationToken);
            return result.ToHttpResult();
        })
        .WithName("GetBillingOverview");

        group.MapGet("/transactions", async (
            ClaimsPrincipal user,
            ISender sender,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var result = await sender.Send(
                new GetTransactionsQuery(userId.Value, page, pageSize),
                cancellationToken);

            return result.ToHttpResult();
        })
        .WithName("GetBillingTransactions");

        group.MapPost("/sessions", async (
            [FromBody] CreateSessionRequest request,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var prefix = request.Role == DepositHoldRole.Seller ? "seller-deposit" : "buyer-deposit";
            var idempotencyKey = $"{prefix}:{request.LotId}:{userId.Value}";

            var result = await sender.Send(
                new CreateOrGetPaymentSessionCommand(
                    Guid.NewGuid(),
                    request.LotId,
                    request.BidId,
                    userId.Value,
                    request.Role,
                    DepositHold.FixedDepositAmount,
                    idempotencyKey),
                cancellationToken);

            return result.ToHttpResult();
        })
        .WithName("CreateOrGetCheckoutSession");

        group.MapGet("/sessions/{sessionId:guid}", async (
            Guid sessionId,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var result = await sender.Send(new GetPaymentSessionQuery(sessionId, userId.Value), cancellationToken);
            return result.ToHttpResult();
        })
        .WithName("GetCheckoutSession");

        group.MapPost("/webhooks/payment", async (
            [FromBody] CheckoutWebhookRequest request,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null) return Results.Unauthorized();

            var result = await sender.Send(
                new ProcessCheckoutWebhookCommand(
                    request.SessionId,
                    userId.Value,
                    request.Cancelled,
                    request.CardNumber,
                    request.Expiry,
                    request.Cvc,
                    request.CardHolder),
                cancellationToken);

            return result.ToHttpResult();
        })
        .WithName("ProcessCheckoutWebhook");

        return app;
    }
}
