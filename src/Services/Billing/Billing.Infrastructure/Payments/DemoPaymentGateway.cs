using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Billing.Application.Abstractions;
using Billing.Domain.Errors;
using BuildingBlocks.Domain;

namespace Billing.Infrastructure.Payments;

public sealed partial class DemoPaymentGateway : IPaymentGateway
{
    public const string DeclineTestCard = "4000000000000002";

    private readonly ConcurrentDictionary<string, PaymentGatewayResult> _processed = new();

    [GeneratedRegex(@"^(0[1-9]|1[0-2])\/(\d{2})$", RegexOptions.Compiled)]
    private static partial Regex ExpiryRegex();

    public Task<Result<CardAuthorizationResult>> AuthorizeCardHoldAsync(
        string cardNumber,
        string expiry,
        string cvc,
        string cardHolder,
        decimal amount,
        string currency,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var digits = new string((cardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.Length < 13 || digits.Length > 19)
        {
            return Task.FromResult(Result.Failure<CardAuthorizationResult>(
                BillingErrors.InvalidCardData("Введите корректный номер карты (16 цифр).")));
        }

        var expiryMatch = ExpiryRegex().Match((expiry ?? string.Empty).Trim());
        if (!expiryMatch.Success)
        {
            return Task.FromResult(Result.Failure<CardAuthorizationResult>(
                BillingErrors.InvalidCardData("Укажите срок действия карты в формате MM/YY.")));
        }

        var month = int.Parse(expiryMatch.Groups[1].Value);
        var year = 2000 + int.Parse(expiryMatch.Groups[2].Value);
        var expiryEndUtc = new DateTime(year, month, DateTime.DaysInMonth(year, month), 23, 59, 59, DateTimeKind.Utc);
        if (expiryEndUtc < DateTime.UtcNow)
        {
            return Task.FromResult(Result.Failure<CardAuthorizationResult>(
                BillingErrors.InvalidCardData("Срок действия карты истёк.")));
        }

        var cvcDigits = new string((cvc ?? string.Empty).Where(char.IsDigit).ToArray());
        if (cvcDigits.Length < 3 || cvcDigits.Length > 4)
        {
            return Task.FromResult(Result.Failure<CardAuthorizationResult>(
                BillingErrors.InvalidCardData("Введите корректный CVC/CVV код (3 или 4 цифры).")));
        }

        if (string.IsNullOrWhiteSpace(cardHolder) || cardHolder.Trim().Length < 2)
        {
            return Task.FromResult(Result.Failure<CardAuthorizationResult>(
                BillingErrors.InvalidCardData("Укажите имя держателя карты.")));
        }

        if (digits == DeclineTestCard)
        {
            return Task.FromResult(Result.Failure<CardAuthorizationResult>(
                BillingErrors.CardDeclined("Банк отклонил предавторизацию: недостаточно средств на карте.")));
        }

        var res = GetOrCreate("hold", idempotencyKey);
        var last4 = digits[^4..];
        return Task.FromResult(Result.Success(new CardAuthorizationResult(res.GatewayReference, last4, res.ProcessedAtUtc)));
    }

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
            return new PaymentGatewayResult($"acquiring-{operation}-{hash}", DateTime.UtcNow);
        });
    }
}
