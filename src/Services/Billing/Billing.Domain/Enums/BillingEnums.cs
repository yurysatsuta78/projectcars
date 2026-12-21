namespace Billing.Domain.Enums;

public enum DepositHoldStatus
{
    Frozen = 1,
    Released = 2,
    Captured = 3
}

public enum DepositHoldRole
{
    Buyer = 1,
    Seller = 2
}

public enum PaymentSessionStatus
{
    Pending = 1,
    Authorized = 2,
    Declined = 3,
    Cancelled = 4,
    Expired = 5
}

public enum ReceiptType
{
    Freeze = 1,
    Release = 2,
    Capture = 3
}
