using System.Security.Claims;
using Billing.Application.Features.Transactions;
using Billing.Application.Features.Wallet;
using BuildingBlocks.Web.Extensions;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Billing.WebApi.Endpoints;

public static class BillingEndpoints
{
    public sealed record DemoTopUpRequest(decimal Amount, string? IdempotencyKey = null);

    public static IEndpointRouteBuilder MapBillingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/billing")
            .WithTags("Billing")
            .RequireAuthorization(JwtAuthExtensions.RequireUserPolicy);

        group.MapGet("/wallet", async (
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(new GetWalletQuery(userId.Value), cancellationToken);
            return result.ToHttpResult();
        })
        .WithName("GetWallet");

        group.MapPost("/wallet/demo-topup", async (
            [FromBody] DemoTopUpRequest request,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetUserId();
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(
                new DemoTopUpCommand(userId.Value, request.Amount, request.IdempotencyKey),
                cancellationToken);

            return result.ToHttpResult();
        })
        .WithName("DemoTopUpWallet");

        group.MapGet("/transactions", async (
            ClaimsPrincipal user,
            ISender sender,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default) =>
        {
            var userId = user.GetUserId();
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(
                new GetTransactionsQuery(userId.Value, page, pageSize),
                cancellationToken);

            return result.ToHttpResult();
        })
        .WithName("GetBillingTransactions");

        return app;
    }
}
