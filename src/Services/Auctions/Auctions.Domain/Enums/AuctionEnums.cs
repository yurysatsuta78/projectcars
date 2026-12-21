namespace Auctions.Domain.Enums;

public enum AuctionStatus
{
    PendingSellerDeposit = 1,
    PendingModeration = 2,
    Rejected = 3,
    Scheduled = 4,
    Active = 5,
    NoBids = 6,
    ReserveNotMet = 7,
    PendingConfirmation = 8,
    Completed = 9,
    Cancelled = 10,
    CancelledByBuyer = 11,
    CancelledBySeller = 12,
    Disputed = 13
}

public enum BidStatus
{
    PendingDeposit = 1,
    Accepted = 2,
    Rejected = 3
}

public enum DisputeStatus
{
    Open = 1,
    Resolved = 2
}

public enum DisputeResolution
{
    BuyerWins = 1,
    SellerWins = 2,
    MutualCancel = 3
}
