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

public enum ReceiptType
{
    TopUp = 1,
    Freeze = 2,
    Release = 3,
    Capture = 4
}
