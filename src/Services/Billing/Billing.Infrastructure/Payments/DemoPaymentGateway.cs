using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Billing.Application.Abstractions;
using BuildingBlocks.Domain;

namespace Billing.Infrastructure.Payments;

public sealed class DemoPaymentGateway : IPaymentGateway
{
    private readonly ConcurrentDictionary<string, PaymentGatewayResult> _processed = new();

    public Task<Result<PaymentGatewayResult>> TopUpAsync(
        Guid userId,
        decimal amount,
        string currency,
        string idempotencyKey,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success(GetOrCreate("topup", idempotencyKey)));

    public Task<Result<PaymentGatewayResult>> AuthorizeHoldAsync(
        Guid userId,
        Guid lotId,
        decimal amount,
        string currency,
        string idempotencyKey,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success(GetOrCreate("hold", idempotencyKey)));

    public Task<Result<PaymentGatewayResult>> ReleaseHoldAsync(
        string gatewayReference,
        decimal amount,
        string idempotencyKey,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success(GetOrCreate("release", idempotencyKey)));

    public Task<Result<PaymentGatewayResult>> CaptureHoldAsync(
        string gatewayReference,
        decimal amount,
        string idempotencyKey,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success(GetOrCreate("capture", idempotencyKey)));

    private PaymentGatewayResult GetOrCreate(string operation, string idempotencyKey)
    {
        var cacheKey = $"{operation}:{idempotencyKey}";
        return _processed.GetOrAdd(cacheKey, key =>
        {
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..12].ToLowerInvariant();
            return new PaymentGatewayResult($"demo-{operation}-{hash}", DateTime.UtcNow);
        });
    }
}
