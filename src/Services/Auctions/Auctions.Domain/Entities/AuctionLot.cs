using System.Security.Cryptography;
using Auctions.Domain.Enums;
using Auctions.Domain.Errors;
using Auctions.Domain.ValueObjects;
using BuildingBlocks.Domain;

namespace Auctions.Domain.Entities;

public sealed class AuctionLot : Entity
{
    public const decimal FixedDepositAmount = 50m;
    public const int DefaultBanDays = 30;
    public static readonly TimeSpan AntiSnipingWindow = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan AntiSnipingExtension = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan ReserveDecisionWindow = TimeSpan.FromHours(24);
    public static readonly TimeSpan DealConfirmationWindow = TimeSpan.FromDays(7);
    public static readonly TimeSpan VinPlateRetentionWindow = TimeSpan.FromHours(24);

    private readonly List<AuctionLotImage> _images = [];
    private readonly List<Bid> _bids = [];
    private readonly List<LotQuestion> _questions = [];
    private readonly List<AuctionDispute> _disputes = [];

    private AuctionLot()
    {
    }

    public Guid SellerId { get; private set; }
    public Guid GenerationId { get; private set; }
    public Guid CityId { get; private set; }

    // Car specs (aligned with Listings)
    public int ProdYear { get; private set; }
    public int Mileage { get; private set; }
    public double EngineVolume { get; private set; }
    public int EnginePower { get; private set; }
    public string EngineType { get; private set; } = string.Empty;
    public string TransmissionType { get; private set; } = string.Empty;
    public string DriveTrain { get; private set; } = string.Empty;
    public string BodyType { get; private set; } = string.Empty;
    public string Color { get; private set; } = string.Empty;
    public string InteriorColor { get; private set; } = string.Empty;
    public string InteriorMaterial { get; private set; } = string.Empty;
    public string CarState { get; private set; } = string.Empty;
    public string RegistrationCountry { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public AuctionCarOptions Options { get; private set; } = new();

    // VIN & moderation
    public string? Vin { get; private set; }
    public string? VinPlateImageUrl { get; private set; }
    public bool IsVinVerified { get; private set; }
    public DateTime? ModeratedAtUtc { get; private set; }
    public string? ModerationComment { get; private set; }

    // Auction pricing & state
    public decimal StartPrice { get; private set; }
    public decimal BidStep { get; private set; }
    public decimal? ReservePrice { get; private set; }
    public decimal DepositAmount { get; private set; } = FixedDepositAmount;
    public decimal CurrentPrice { get; private set; }
    public Guid? CurrentWinnerId { get; private set; }
    public int BidCount { get; private set; }
    public int DurationHours { get; private set; }
    public DateTime? RequestedStartsAtUtc { get; private set; }
    public DateTime StartsAtUtc { get; private set; }
    public DateTime EndsAtUtc { get; private set; }
    public DateTime? ReserveDecisionDeadlineUtc { get; private set; }
    public DateTime? ConfirmationDeadlineUtc { get; private set; }
    public string? DealConfirmationCode { get; private set; }
    public DateTime? SellerConfirmedAtUtc { get; private set; }
    public DateTime? BuyerConfirmedAtUtc { get; private set; }
    public AuctionStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public uint RowVersion { get; private set; }

    public GenerationReplica? Generation { get; private set; }
    public CityReplica? City { get; private set; }
    public UserReplica? Seller { get; private set; }
    public UserReplica? CurrentWinner { get; private set; }

    public IReadOnlyCollection<AuctionLotImage> Images => _images.AsReadOnly();
    public IReadOnlyCollection<Bid> Bids => _bids.AsReadOnly();
    public IReadOnlyCollection<LotQuestion> Questions => _questions.AsReadOnly();
    public IReadOnlyCollection<AuctionDispute> Disputes => _disputes.AsReadOnly();

    public bool IsReserveMet => !ReservePrice.HasValue || (BidCount > 0 && CurrentPrice >= ReservePrice.Value);

    public static Result<AuctionLot> Create(
        Guid sellerId,
        Guid generationId,
        Guid cityId,
        int prodYear,
        int mileage,
        double engineVolume,
        int enginePower,
        string engineType,
        string transmissionType,
        string driveTrain,
        string bodyType,
        string color,
        string interiorColor,
        string interiorMaterial,
        string carState,
        string registrationCountry,
        string description,
        string? vin,
        string? vinPlateImageUrl,
        decimal startPrice,
        decimal bidStep,
        decimal? reservePrice,
        int durationHours,
        DateTime? requestedStartsAtUtc,
        DateTime nowUtc,
        AuctionCarOptions? options = null)
    {
        if (!VinValidator.IsValid(vin))
        {
            return AuctionErrors.InvalidVin();
        }

        if (startPrice <= 0m)
        {
            return Error.Validation("Auctions.InvalidStartPrice", "Стартовая цена должна быть больше 0.");
        }

        if (bidStep <= 0m)
        {
            return Error.Validation("Auctions.InvalidBidStep", "Шаг ставки должен быть больше 0.");
        }

        if (reservePrice.HasValue && reservePrice.Value < startPrice)
        {
            return Error.Validation("Auctions.InvalidReservePrice", "Резервная цена не может быть меньше стартовой.");
        }

        if (durationHours < 1 || durationHours > 24 * 14)
        {
            return Error.Validation("Auctions.InvalidDuration", "Длительность аукциона должна быть от 1 часа до 14 дней.");
        }

        var normalizedStart = decimal.Round(startPrice, 2, MidpointRounding.AwayFromZero);
        var normalizedStep = decimal.Round(bidStep, 2, MidpointRounding.AwayFromZero);
        var normalizedReserve = reservePrice.HasValue
            ? decimal.Round(reservePrice.Value, 2, MidpointRounding.AwayFromZero)
            : (decimal?)null;

        var startsAt = requestedStartsAtUtc ?? nowUtc;

        return new AuctionLot
        {
            Id = Guid.NewGuid(),
            SellerId = sellerId,
            GenerationId = generationId,
            CityId = cityId,
            ProdYear = prodYear,
            Mileage = mileage,
            EngineVolume = engineVolume,
            EnginePower = enginePower,
            EngineType = engineType.Trim(),
            TransmissionType = transmissionType.Trim(),
            DriveTrain = driveTrain.Trim(),
            BodyType = bodyType.Trim(),
            Color = color.Trim(),
            InteriorColor = interiorColor.Trim(),
            InteriorMaterial = interiorMaterial.Trim(),
            CarState = carState.Trim(),
            RegistrationCountry = registrationCountry.Trim(),
            Description = description.Trim(),
            Options = options ?? new AuctionCarOptions(),
            Vin = VinValidator.Normalize(vin),
            VinPlateImageUrl = string.IsNullOrWhiteSpace(vinPlateImageUrl) ? null : vinPlateImageUrl.Trim(),
            IsVinVerified = false,
            StartPrice = normalizedStart,
            BidStep = normalizedStep,
            ReservePrice = normalizedReserve,
            DepositAmount = FixedDepositAmount,
            CurrentPrice = normalizedStart,
            BidCount = 0,
            DurationHours = durationHours,
            RequestedStartsAtUtc = requestedStartsAtUtc,
            StartsAtUtc = startsAt,
            EndsAtUtc = startsAt.AddHours(durationHours),
            Status = AuctionStatus.PendingSellerDeposit,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };
    }

    public AuctionLotImage AddImage(string imageUrl, bool isMain = false)
    {
        var sortOrder = _images.Count == 0 ? 0 : _images.Max(i => i.SortOrder) + 1;
        var shouldBeMain = isMain || _images.Count == 0;
        if (shouldBeMain)
        {
            foreach (var img in _images)
            {
                img.SetMain(false);
            }
        }

        var image = AuctionLotImage.Create(Id, imageUrl, sortOrder, shouldBeMain);
        _images.Add(image);
        return image;
    }

    public Result MarkSellerDepositFrozen(DateTime nowUtc)
    {
        if (Status != AuctionStatus.PendingSellerDeposit)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(MarkSellerDepositFrozen));
        }

        Status = AuctionStatus.PendingModeration;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result MarkSellerDepositFailed(string reason, DateTime nowUtc)
    {
        if (Status != AuctionStatus.PendingSellerDeposit)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(MarkSellerDepositFailed));
        }

        Status = AuctionStatus.Cancelled;
        ModerationComment = reason;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result Approve(
        bool startImmediately,
        DateTime? scheduledStartsAtUtc,
        bool isVinVerified,
        string? comment,
        DateTime nowUtc)
    {
        if (Status != AuctionStatus.PendingModeration)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(Approve));
        }

        DateTime effectiveStart;
        if (startImmediately)
        {
            effectiveStart = nowUtc;
            Status = AuctionStatus.Active;
        }
        else
        {
            effectiveStart = scheduledStartsAtUtc ?? RequestedStartsAtUtc ?? nowUtc;
            if (effectiveStart <= nowUtc)
            {
                effectiveStart = nowUtc;
                Status = AuctionStatus.Active;
            }
            else
            {
                Status = AuctionStatus.Scheduled;
            }
        }

        StartsAtUtc = effectiveStart;
        EndsAtUtc = effectiveStart.AddHours(DurationHours);
        IsVinVerified = !string.IsNullOrWhiteSpace(Vin) && isVinVerified;
        ModeratedAtUtc = nowUtc;
        ModerationComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result Reject(string reason, DateTime nowUtc)
    {
        if (Status != AuctionStatus.PendingModeration)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(Reject));
        }

        Status = AuctionStatus.Rejected;
        ModeratedAtUtc = nowUtc;
        ModerationComment = string.IsNullOrWhiteSpace(reason) ? "Отклонено модератором." : reason.Trim();
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result StartScheduled(DateTime nowUtc)
    {
        if (Status != AuctionStatus.Scheduled)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(StartScheduled));
        }

        Status = AuctionStatus.Active;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public decimal GetMinimumNextBid() =>
        BidCount == 0 ? StartPrice : CurrentPrice + BidStep;

    public Result ValidateBidEligibility(
        Guid bidderId,
        decimal amount,
        DateTime nowUtc,
        DateTime? bidderBannedUntilUtc)
    {
        if (Status != AuctionStatus.Active)
        {
            return AuctionErrors.AuctionNotActive();
        }

        if (nowUtc >= EndsAtUtc)
        {
            return AuctionErrors.AuctionAlreadyEnded();
        }

        if (bidderId == SellerId)
        {
            return AuctionErrors.SellerCannotBid();
        }

        if (bidderBannedUntilUtc.HasValue && bidderBannedUntilUtc.Value > nowUtc)
        {
            return AuctionErrors.UserAuctionBanned(bidderBannedUntilUtc.Value);
        }

        var minNext = GetMinimumNextBid();
        if (amount < minNext)
        {
            return AuctionErrors.BidTooLow(minNext);
        }

        return Result.Success();
    }

    public Result<(Bid Bid, bool AntiSnipingTriggered)> PlaceAcceptedBid(
        Guid bidderId,
        decimal amount,
        DateTime nowUtc,
        DateTime? bidderBannedUntilUtc)
    {
        var eligibility = ValidateBidEligibility(bidderId, amount, nowUtc, bidderBannedUntilUtc);
        if (eligibility.IsFailure)
        {
            return eligibility.Error;
        }

        var bid = Bid.CreateAccepted(Id, bidderId, amount, nowUtc);
        _bids.Add(bid);

        var antiSniping = ApplyAcceptedBidState(bid, nowUtc);
        return (bid, antiSniping);
    }

    public Result<Bid> CreatePendingDepositBid(
        Guid bidderId,
        decimal amount,
        DateTime nowUtc,
        DateTime? bidderBannedUntilUtc)
    {
        var eligibility = ValidateBidEligibility(bidderId, amount, nowUtc, bidderBannedUntilUtc);
        if (eligibility.IsFailure)
        {
            return eligibility.Error;
        }

        var bid = Bid.CreatePendingDeposit(Id, bidderId, amount, nowUtc);
        _bids.Add(bid);
        UpdatedAtUtc = nowUtc;
        return bid;
    }

    public (bool Accepted, bool AntiSnipingTriggered, string? RejectionReason) ApplyPendingBidAfterDepositFrozen(
        Bid bid,
        DateTime nowUtc)
    {
        if (Status != AuctionStatus.Active || nowUtc >= EndsAtUtc)
        {
            const string endedReason = "Торги по лоту уже завершились во время заморозки задатка.";
            bid.MarkRejected(endedReason);
            UpdatedAtUtc = nowUtc;
            return (false, false, endedReason);
        }

        var minNext = GetMinimumNextBid();
        if (bid.Amount < minNext)
        {
            var outbidReason = $"Ставка ${bid.Amount:N0} была перебита во время заморозки задатка (минимум сейчас: ${minNext:N0}). Задаток $50 остался активным на этот лот — вы можете сразу сделать новую ставку.";
            bid.MarkRejected(outbidReason);
            UpdatedAtUtc = nowUtc;
            return (false, false, outbidReason);
        }

        bid.MarkAccepted();
        var antiSniping = ApplyAcceptedBidState(bid, nowUtc);
        return (true, antiSniping, null);
    }

    private bool ApplyAcceptedBidState(Bid bid, DateTime nowUtc)
    {
        CurrentPrice = bid.Amount;
        CurrentWinnerId = bid.BidderId;
        BidCount++;
        UpdatedAtUtc = nowUtc;

        var antiSnipingTriggered = false;
        if (EndsAtUtc - nowUtc < AntiSnipingWindow)
        {
            EndsAtUtc = EndsAtUtc.Add(AntiSnipingExtension);
            antiSnipingTriggered = true;
        }

        return antiSnipingTriggered;
    }

    public Result<AuctionStatus> CloseExpired(DateTime nowUtc)
    {
        if (Status != AuctionStatus.Active)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(CloseExpired));
        }

        if (BidCount == 0 || CurrentWinnerId is null)
        {
            Status = AuctionStatus.NoBids;
        }
        else if (ReservePrice.HasValue && CurrentPrice < ReservePrice.Value)
        {
            Status = AuctionStatus.ReserveNotMet;
            ReserveDecisionDeadlineUtc = nowUtc.Add(ReserveDecisionWindow);
        }
        else
        {
            EnterPendingConfirmation(nowUtc);
        }

        UpdatedAtUtc = nowUtc;
        return Status;
    }

    public Result AcceptHighestBidUnderReserve(Guid actorUserId, DateTime nowUtc)
    {
        if (actorUserId != SellerId)
        {
            return AuctionErrors.OnlySellerAllowed();
        }

        if (Status != AuctionStatus.ReserveNotMet)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(AcceptHighestBidUnderReserve));
        }

        EnterPendingConfirmation(nowUtc);
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result RejectHighestBidUnderReserve(Guid actorUserId, DateTime nowUtc)
    {
        if (actorUserId != SellerId)
        {
            return AuctionErrors.OnlySellerAllowed();
        }

        if (Status != AuctionStatus.ReserveNotMet)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(RejectHighestBidUnderReserve));
        }

        Status = AuctionStatus.Cancelled;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result ExpireReserveDecision(DateTime nowUtc)
    {
        if (Status != AuctionStatus.ReserveNotMet)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(ExpireReserveDecision));
        }

        Status = AuctionStatus.Cancelled;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result ConfirmDealByCode(Guid sellerUserId, string code, DateTime nowUtc)
    {
        if (sellerUserId != SellerId)
        {
            return AuctionErrors.OnlySellerAllowed();
        }

        if (Status != AuctionStatus.PendingConfirmation)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(ConfirmDealByCode));
        }

        if (string.IsNullOrWhiteSpace(DealConfirmationCode) ||
            !string.Equals(DealConfirmationCode, code.Trim(), StringComparison.Ordinal))
        {
            return AuctionErrors.InvalidDealCode();
        }

        SellerConfirmedAtUtc = nowUtc;
        BuyerConfirmedAtUtc = nowUtc;
        Status = AuctionStatus.Completed;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result<bool> ConfirmDealByParticipant(Guid actorUserId, DateTime nowUtc)
    {
        if (Status != AuctionStatus.PendingConfirmation)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(ConfirmDealByParticipant));
        }

        if (actorUserId == SellerId)
        {
            SellerConfirmedAtUtc ??= nowUtc;
        }
        else if (CurrentWinnerId.HasValue && actorUserId == CurrentWinnerId.Value)
        {
            BuyerConfirmedAtUtc ??= nowUtc;
        }
        else
        {
            return AuctionErrors.NotLotParticipant();
        }

        var completed = SellerConfirmedAtUtc.HasValue && BuyerConfirmedAtUtc.HasValue;
        if (completed)
        {
            Status = AuctionStatus.Completed;
        }

        UpdatedAtUtc = nowUtc;
        return completed;
    }

    public Result AutoCompleteExpiredConfirmation(DateTime nowUtc)
    {
        if (Status != AuctionStatus.PendingConfirmation)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(AutoCompleteExpiredConfirmation));
        }

        Status = AuctionStatus.Completed;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result<AuctionStatus> CancelDeal(Guid actorUserId, DateTime nowUtc)
    {
        if (Status != AuctionStatus.PendingConfirmation)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(CancelDeal));
        }

        if (actorUserId == SellerId)
        {
            Status = AuctionStatus.CancelledBySeller;
        }
        else if (CurrentWinnerId.HasValue && actorUserId == CurrentWinnerId.Value)
        {
            Status = AuctionStatus.CancelledByBuyer;
        }
        else
        {
            return AuctionErrors.NotLotParticipant();
        }

        UpdatedAtUtc = nowUtc;
        return Status;
    }

    public Result<AuctionDispute> OpenDispute(
        Guid actorUserId,
        string reason,
        IReadOnlyList<string> evidenceImageUrls,
        DateTime nowUtc)
    {
        if (Status != AuctionStatus.PendingConfirmation)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(OpenDispute));
        }

        var isParticipant = actorUserId == SellerId ||
                            (CurrentWinnerId.HasValue && actorUserId == CurrentWinnerId.Value);
        if (!isParticipant)
        {
            return AuctionErrors.NotLotParticipant();
        }

        if (_disputes.Any(d => d.Status == DisputeStatus.Open))
        {
            return AuctionErrors.DisputeAlreadyOpen();
        }

        var dispute = AuctionDispute.Create(Id, actorUserId, reason, evidenceImageUrls, nowUtc);
        _disputes.Add(dispute);
        Status = AuctionStatus.Disputed;
        UpdatedAtUtc = nowUtc;
        return dispute;
    }

    public Result<AuctionDispute> ResolveOpenDispute(
        Guid adminUserId,
        DisputeResolution resolution,
        string comment,
        int? banDays,
        DateTime nowUtc)
    {
        if (Status != AuctionStatus.Disputed)
        {
            return AuctionErrors.InvalidStatusTransition(Status.ToString(), nameof(ResolveOpenDispute));
        }

        var openDispute = _disputes.FirstOrDefault(d => d.Status == DisputeStatus.Open);
        if (openDispute is null)
        {
            return AuctionErrors.DisputeNotFound();
        }

        var effectiveBanDays = resolution == DisputeResolution.MutualCancel
            ? (int?)null
            : (banDays.HasValue && banDays.Value >= 0 ? banDays.Value : DefaultBanDays);

        var resolveResult = openDispute.Resolve(adminUserId, resolution, comment, effectiveBanDays, nowUtc);
        if (resolveResult.IsFailure)
        {
            return resolveResult.Error;
        }

        Status = resolution switch
        {
            DisputeResolution.BuyerWins => AuctionStatus.CancelledBySeller,
            DisputeResolution.SellerWins => AuctionStatus.CancelledByBuyer,
            DisputeResolution.MutualCancel => AuctionStatus.Cancelled,
            _ => AuctionStatus.Cancelled
        };

        UpdatedAtUtc = nowUtc;
        return openDispute;
    }

    public LotQuestion AddQuestion(Guid authorId, string questionText, DateTime nowUtc)
    {
        var question = LotQuestion.Create(Id, authorId, questionText, nowUtc);
        _questions.Add(question);
        UpdatedAtUtc = nowUtc;
        return question;
    }

    public void ClearVinPlateImage(DateTime nowUtc)
    {
        VinPlateImageUrl = null;
        UpdatedAtUtc = nowUtc;
    }

    private void EnterPendingConfirmation(DateTime nowUtc)
    {
        Status = AuctionStatus.PendingConfirmation;
        ConfirmationDeadlineUtc = nowUtc.Add(DealConfirmationWindow);
        DealConfirmationCode = RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString();
    }
}
