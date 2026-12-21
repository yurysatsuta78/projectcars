using BuildingBlocks.Domain;

namespace Billing.Domain.Errors;

public static class BillingErrors
{
    public static Error InvalidAmount(string message = "Сумма должна быть больше 0.") =>
        Error.Validation("Billing.InvalidAmount", message);

    public static Error UserAuctionBanned(DateTime bannedUntilUtc) =>
        Error.Forbidden(
            "Billing.UserAuctionBanned",
            $"Участие в аукционах заблокировано до {bannedUntilUtc:dd.MM.yyyy HH:mm} UTC.");

    public static Error PaymentSessionNotFound(Guid sessionId) =>
        Error.NotFound("Billing.PaymentSessionNotFound", $"Платёжная сессия '{sessionId}' не найдена.");

    public static Error PaymentSessionNotPending(string status) =>
        Error.Conflict("Billing.PaymentSessionClosed", $"Платёжная сессия уже завершена (статус: {status}).");

    public static Error PaymentSessionExpired() =>
        Error.Conflict("Billing.PaymentSessionExpired", "Время платёжной сессии истекло. Повторите попытку.");

    public static Error InvalidCardData(string reason) =>
        Error.Validation("Billing.InvalidCardData", reason);

    public static Error CardDeclined(string reason) =>
        Error.Conflict("Billing.CardDeclined", reason);

    public static Error DepositHoldAlreadyResolved(Guid holdId, string status) =>
        Error.Conflict(
            "Billing.DepositHoldAlreadyResolved",
            $"Холд '{holdId}' уже находится в финальном статусе '{status}'.");

    public static Error PaymentGatewayFailed(string reason) =>
        Error.Failure("Billing.PaymentGatewayFailed", reason);
}
