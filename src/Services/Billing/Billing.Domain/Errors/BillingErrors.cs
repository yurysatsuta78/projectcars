using BuildingBlocks.Domain;

namespace Billing.Domain.Errors;

public static class BillingErrors
{
    public static Error WalletNotFound(Guid userId) =>
        Error.NotFound("Billing.WalletNotFound", $"Wallet for user '{userId}' was not found.");

    public static Error InvalidAmount(string message = "Amount must be greater than zero.") =>
        Error.Validation("Billing.InvalidAmount", message);

    public static Error InsufficientFunds(decimal required, decimal available) =>
        Error.Conflict(
            "Billing.InsufficientFunds",
            $"Insufficient available balance. Required: ${required:F2}, available: ${available:F2}.");

    public static Error InsufficientFrozenFunds(decimal required, decimal frozen) =>
        Error.Conflict(
            "Billing.InsufficientFrozenFunds",
            $"Insufficient frozen balance. Required: ${required:F2}, frozen: ${frozen:F2}.");

    public static Error UserAuctionBanned(DateTime bannedUntilUtc) =>
        Error.Forbidden(
            "Billing.UserAuctionBanned",
            $"User is restricted from participating in auctions until {bannedUntilUtc:yyyy-MM-dd HH:mm} UTC.");

    public static Error DepositHoldNotFound(Guid lotId, Guid userId) =>
        Error.NotFound(
            "Billing.DepositHoldNotFound",
            $"Active deposit hold for user '{userId}' on lot '{lotId}' was not found.");

    public static Error DepositHoldAlreadyResolved(Guid holdId, string status) =>
        Error.Conflict(
            "Billing.DepositHoldAlreadyResolved",
            $"Deposit hold '{holdId}' is already in terminal status '{status}'.");

    public static Error PaymentGatewayFailed(string reason) =>
        Error.Failure("Billing.PaymentGatewayFailed", reason);
}
