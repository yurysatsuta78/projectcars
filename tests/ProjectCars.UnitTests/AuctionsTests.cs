using Auctions.Domain.Entities;
using Auctions.Domain.Enums;
using Auctions.Domain.ValueObjects;
using Xunit;

namespace ProjectCars.UnitTests;

public sealed class AuctionsTests
{
    private static AuctionLot CreateSampleLot(
        Guid? sellerId = null,
        decimal startPrice = 10_000m,
        decimal bidStep = 500m,
        decimal? reservePrice = 12_000m,
        string? vin = "1HGCM82633A004352",
        string? vinPlateUrl = "auctions-vin-private/plate.jpg",
        DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        var result = AuctionLot.Create(
            sellerId: sellerId ?? Guid.NewGuid(),
            generationId: Guid.NewGuid(),
            cityId: Guid.NewGuid(),
            prodYear: 2021,
            mileage: 45_000,
            engineVolume: 2.0,
            enginePower: 249,
            engineType: "Бензин",
            transmissionType: "Автомат",
            driveTrain: "Полный",
            bodyType: "Седан",
            color: "Чёрный",
            interiorColor: "Чёрный",
            interiorMaterial: "Кожа",
            carState: "Отличное",
            registrationCountry: "Беларусь",
            description: "Отличный автомобиль без ДТП.",
            vin: vin,
            vinPlateImageUrl: vinPlateUrl,
            startPrice: startPrice,
            bidStep: bidStep,
            reservePrice: reservePrice,
            durationHours: 24,
            requestedStartsAtUtc: null,
            nowUtc: now);

        Assert.True(result.IsSuccess);
        return result.Value;
    }

    [Theory]
    [InlineData("1HGCM82633A004352", true)]
    [InlineData("wbaph5c55ba123456", true)]
    [InlineData("", true)]
    [InlineData(null, true)]
    [InlineData("1HGCM82633A00435", false)]  // 16 chars
    [InlineData("1HGCM82633I004352", false)] // contains I
    [InlineData("1HGCM82633O004352", false)] // contains O
    [InlineData("1HGCM82633Q004352", false)] // contains Q
    public void VinValidator_EnforcesIso3779(string? vin, bool expected)
    {
        Assert.Equal(expected, VinValidator.IsValid(vin));
    }

    [Fact]
    public void AuctionLot_BiddingRules_And_AntiSniping_WorkCorrectly()
    {
        var now = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        var sellerId = Guid.NewGuid();
        var bidder1 = Guid.NewGuid();
        var bidder2 = Guid.NewGuid();

        var lot = CreateSampleLot(sellerId: sellerId, startPrice: 10_000m, bidStep: 500m, reservePrice: 12_000m, nowUtc: now);
        Assert.Equal(AuctionStatus.PendingSellerDeposit, lot.Status);

        Assert.True(lot.MarkSellerDepositFrozen(now).IsSuccess);
        Assert.Equal(AuctionStatus.PendingModeration, lot.Status);

        Assert.True(lot.Approve(startImmediately: true, null, isVinVerified: true, null, now).IsSuccess);
        Assert.Equal(AuctionStatus.Active, lot.Status);
        Assert.True(lot.IsVinVerified);

        // Seller cannot bid
        var selfBid = lot.PlaceAcceptedBid(sellerId, 10_000m, now, null);
        Assert.True(selfBid.IsFailure);
        Assert.Equal("Auctions.SellerCannotBid", selfBid.Error.Code);

        // Banned user cannot bid
        var bannedBid = lot.PlaceAcceptedBid(bidder1, 10_000m, now, now.AddDays(10));
        Assert.True(bannedBid.IsFailure);
        Assert.Equal("Auctions.UserBanned", bannedBid.Error.Code);

        // First bid at StartPrice succeeds without anti-sniping
        var bid1 = lot.PlaceAcceptedBid(bidder1, 10_000m, now.AddHours(1), null);
        Assert.True(bid1.IsSuccess);
        Assert.False(bid1.Value.AntiSnipingTriggered);
        Assert.Equal(10_000m, lot.CurrentPrice);
        Assert.Equal(10_500m, lot.GetMinimumNextBid());

        // Bid below step fails
        var tooLow = lot.PlaceAcceptedBid(bidder2, 10_200m, now.AddHours(1), null);
        Assert.True(tooLow.IsFailure);
        Assert.Equal("Auctions.BidTooLow", tooLow.Error.Code);

        // Bid within last 2 minutes triggers anti-sniping (+2 min)
        var originalEnd = lot.EndsAtUtc;
        var nearEndTime = originalEnd.AddSeconds(-45);
        var bid2 = lot.PlaceAcceptedBid(bidder2, 12_500m, nearEndTime, null);
        Assert.True(bid2.IsSuccess);
        Assert.True(bid2.Value.AntiSnipingTriggered);
        Assert.Equal(originalEnd.AddMinutes(2), lot.EndsAtUtc);
        Assert.True(lot.IsReserveMet);
    }

    [Fact]
    public void AuctionLot_PendingBid_OutbidDuringSaga_IsRejectedGracefully()
    {
        var now = DateTime.UtcNow;
        var lot = CreateSampleLot(startPrice: 10_000m, bidStep: 500m, reservePrice: null, nowUtc: now);
        lot.MarkSellerDepositFrozen(now);
        lot.Approve(true, null, false, null, now);

        var bidder1 = Guid.NewGuid();
        var bidder2 = Guid.NewGuid();

        var pending = lot.CreatePendingDepositBid(bidder1, 10_000m, now, null);
        Assert.True(pending.IsSuccess);

        // Meanwhile bidder2 places 11_000
        Assert.True(lot.PlaceAcceptedBid(bidder2, 11_000m, now, null).IsSuccess);

        // Now bidder1's deposit finishes freezing -> pending bid is rejected, deposit stays active
        var (accepted, _, reason) = lot.ApplyPendingBidAfterDepositFrozen(pending.Value, now);
        Assert.False(accepted);
        Assert.Equal(BidStatus.Rejected, pending.Value.Status);
        Assert.NotNull(reason);
        Assert.Equal(11_000m, lot.CurrentPrice);
    }

    [Fact]
    public void AuctionLot_DealConfirmationByCode_And_DisputeResolution_And_VinPlateCleanup()
    {
        var now = DateTime.UtcNow;
        var sellerId = Guid.NewGuid();
        var winnerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        // 1. Deal confirmation by 6-digit code
        var lot1 = CreateSampleLot(sellerId: sellerId, startPrice: 5_000m, bidStep: 250m, reservePrice: null, nowUtc: now);
        lot1.MarkSellerDepositFrozen(now);
        lot1.Approve(true, null, isVinVerified: true, null, now);
        lot1.PlaceAcceptedBid(winnerId, 5_000m, now, null);

        var close1 = lot1.CloseExpired(lot1.EndsAtUtc.AddSeconds(1));
        Assert.True(close1.IsSuccess);
        Assert.Equal(AuctionStatus.PendingConfirmation, close1.Value);
        Assert.NotNull(lot1.DealConfirmationCode);
        Assert.Equal(6, lot1.DealConfirmationCode!.Length);

        var wrongCode = lot1.ConfirmDealByCode(sellerId, "000000", now);
        if (lot1.DealConfirmationCode != "000000")
        {
            Assert.True(wrongCode.IsFailure);
        }

        Assert.True(lot1.ConfirmDealByCode(sellerId, lot1.DealConfirmationCode, now).IsSuccess);
        Assert.Equal(AuctionStatus.Completed, lot1.Status);

        // Clear VIN plate photo after 24h while keeping VIN and IsVinVerified
        lot1.ClearVinPlateImage(now.AddHours(25));
        Assert.Null(lot1.VinPlateImageUrl);
        Assert.Equal("1HGCM82633A004352", lot1.Vin);
        Assert.True(lot1.IsVinVerified);

        // 2. Dispute flow
        var lot2 = CreateSampleLot(sellerId: sellerId, startPrice: 5_000m, bidStep: 250m, reservePrice: null, nowUtc: now);
        lot2.MarkSellerDepositFrozen(now);
        lot2.Approve(true, null, false, null, now);
        lot2.PlaceAcceptedBid(winnerId, 5_000m, now, null);
        lot2.CloseExpired(lot2.EndsAtUtc.AddSeconds(1));

        var dispute = lot2.OpenDispute(winnerId, "Автомобиль не соответствует описанию", ["auctions-disputes/1.jpg"], now);
        Assert.True(dispute.IsSuccess);
        Assert.Equal(AuctionStatus.Disputed, lot2.Status);

        var resolved = lot2.ResolveOpenDispute(adminId, DisputeResolution.BuyerWins, "Подтверждено фото-доказательствами", 30, now);
        Assert.True(resolved.IsSuccess);
        Assert.Equal(AuctionStatus.CancelledBySeller, lot2.Status);
        Assert.Equal(DisputeStatus.Resolved, resolved.Value.Status);
    }
}
