using BuildingBlocks.Domain;

namespace Billing.Application.Abstractions;

public sealed record PaymentGatewayResult(string GatewayReference, DateTime ProcessedAtUtc);

public interface IPaymentGateway
{
    Task<Result<PaymentGatewayResult>> TopUpAsync(
        Guid userId,
        decimal amount,
        string currency,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<Result<PaymentGatewayResult>> AuthorizeHoldAsync(
        Guid userId,
        Guid lotId,
        decimal amount,
        string currency,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<Result<PaymentGatewayResult>> ReleaseHoldAsync(
        string gatewayReference,
        decimal amount,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<Result<PaymentGatewayResult>> CaptureHoldAsync(
        string gatewayReference,
        decimal amount,
        string idempotencyKey,
        CancellationToken cancellationToken = default);
}
