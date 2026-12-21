using BuildingBlocks.Domain;

namespace Billing.Application.Abstractions;

public sealed record CardAuthorizationResult(
    string GatewayReference,
    string CardLast4,
    DateTime ProcessedAtUtc);

public sealed record PaymentGatewayResult(
    string GatewayReference,
    DateTime ProcessedAtUtc);

public interface IPaymentGateway
{
    Task<Result<CardAuthorizationResult>> AuthorizeCardHoldAsync(
        string cardNumber,
        string expiry,
        string cvc,
        string cardHolder,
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

public interface IBillingEventPublisher
{
    Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class;
}
