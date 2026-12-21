using Auctions.Domain.Enums;
using Auctions.Domain.Errors;
using BuildingBlocks.Domain;

namespace Auctions.Domain.Entities;

public sealed class AuctionLotImage : Entity
{
    private AuctionLotImage()
    {
    }

    private AuctionLotImage(Guid id, Guid lotId, string imageUrl, int sortOrder, bool isMain)
        : base(id)
    {
        LotId = lotId;
        ImageUrl = imageUrl;
        SortOrder = sortOrder;
        IsMain = isMain;
    }

    public Guid LotId { get; private set; }
    public string ImageUrl { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }
    public bool IsMain { get; private set; }

    public static AuctionLotImage Create(Guid lotId, string imageUrl, int sortOrder, bool isMain) =>
        new(Guid.NewGuid(), lotId, imageUrl, sortOrder, isMain);

    public void SetMain(bool isMain) => IsMain = isMain;
}

public sealed class Bid : Entity
{
    private Bid()
    {
    }

    private Bid(Guid id, Guid lotId, Guid bidderId, decimal amount, BidStatus status, DateTime createdAtUtc)
        : base(id)
    {
        LotId = lotId;
        BidderId = bidderId;
        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        Status = status;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid LotId { get; private set; }
    public Guid BidderId { get; private set; }
    public decimal Amount { get; private set; }
    public BidStatus Status { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public UserReplica? Bidder { get; private set; }

    public static Bid CreateAccepted(Guid lotId, Guid bidderId, decimal amount, DateTime nowUtc) =>
        new(Guid.NewGuid(), lotId, bidderId, amount, BidStatus.Accepted, nowUtc);

    public static Bid CreatePendingDeposit(Guid lotId, Guid bidderId, decimal amount, DateTime nowUtc) =>
        new(Guid.NewGuid(), lotId, bidderId, amount, BidStatus.PendingDeposit, nowUtc);

    public void MarkAccepted()
    {
        Status = BidStatus.Accepted;
        RejectionReason = null;
    }

    public void MarkRejected(string reason)
    {
        Status = BidStatus.Rejected;
        RejectionReason = reason;
    }
}

public sealed class LotQuestion : Entity
{
    private LotQuestion()
    {
    }

    private LotQuestion(Guid id, Guid lotId, Guid authorId, string questionText, DateTime createdAtUtc)
        : base(id)
    {
        LotId = lotId;
        AuthorId = authorId;
        QuestionText = questionText;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid LotId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string QuestionText { get; private set; } = string.Empty;
    public string? AnswerText { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? AnsweredAtUtc { get; private set; }

    public UserReplica? Author { get; private set; }

    public static LotQuestion Create(Guid lotId, Guid authorId, string questionText, DateTime nowUtc) =>
        new(Guid.NewGuid(), lotId, authorId, questionText.Trim(), nowUtc);

    public Result Answer(string answerText, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(answerText))
        {
            return Error.Validation("Auctions.EmptyAnswer", "Текст ответа не может быть пустым.");
        }

        AnswerText = answerText.Trim();
        AnsweredAtUtc = nowUtc;
        return Result.Success();
    }
}

public sealed class AuctionDispute : Entity
{
    private AuctionDispute()
    {
    }

    private AuctionDispute(
        Guid id,
        Guid lotId,
        Guid openedByUserId,
        string reason,
        IReadOnlyList<string> evidenceImageUrls,
        DateTime createdAtUtc)
        : base(id)
    {
        LotId = lotId;
        OpenedByUserId = openedByUserId;
        Reason = reason.Trim();
        EvidenceImageUrls = evidenceImageUrls.ToList();
        CounterpartyEvidenceImageUrls = [];
        Status = DisputeStatus.Open;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid LotId { get; private set; }
    public Guid OpenedByUserId { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public List<string> EvidenceImageUrls { get; private set; } = [];
    public string? CounterpartyResponse { get; private set; }
    public List<string> CounterpartyEvidenceImageUrls { get; private set; } = [];
    public DateTime? CounterpartyRespondedAtUtc { get; private set; }
    public DisputeStatus Status { get; private set; }
    public DisputeResolution? Resolution { get; private set; }
    public string? ResolutionComment { get; private set; }
    public int? BanDays { get; private set; }
    public Guid? ResolvedByAdminId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? ResolvedAtUtc { get; private set; }

    public static AuctionDispute Create(
        Guid lotId,
        Guid openedByUserId,
        string reason,
        IReadOnlyList<string> evidenceImageUrls,
        DateTime nowUtc) =>
        new(Guid.NewGuid(), lotId, openedByUserId, reason, evidenceImageUrls, nowUtc);

    public Result AddCounterpartyResponse(string response, IReadOnlyList<string> evidenceUrls, DateTime nowUtc)
    {
        if (Status != DisputeStatus.Open)
        {
            return Error.Conflict("Auctions.DisputeClosed", "Спор уже закрыт.");
        }

        if (string.IsNullOrWhiteSpace(response))
        {
            return Error.Validation("Auctions.EmptyResponse", "Комментарий ответа не может быть пустым.");
        }

        CounterpartyResponse = response.Trim();
        CounterpartyEvidenceImageUrls = evidenceUrls.ToList();
        CounterpartyRespondedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result Resolve(
        Guid adminUserId,
        DisputeResolution resolution,
        string comment,
        int? banDays,
        DateTime nowUtc)
    {
        if (Status != DisputeStatus.Open)
        {
            return Error.Conflict("Auctions.DisputeAlreadyResolved", "Спор уже был разрешён.");
        }

        Status = DisputeStatus.Resolved;
        Resolution = resolution;
        ResolutionComment = comment.Trim();
        BanDays = banDays;
        ResolvedByAdminId = adminUserId;
        ResolvedAtUtc = nowUtc;
        return Result.Success();
    }
}

public sealed class BidderLotDeposit : Entity
{
    private BidderLotDeposit()
    {
    }

    public BidderLotDeposit(Guid lotId, Guid userId, Guid holdId, decimal amount, DateTime frozenAtUtc)
        : base(Guid.NewGuid())
    {
        LotId = lotId;
        UserId = userId;
        HoldId = holdId;
        Amount = amount;
        FrozenAtUtc = frozenAtUtc;
        IsActive = true;
    }

    public Guid LotId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid HoldId { get; private set; }
    public decimal Amount { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime FrozenAtUtc { get; private set; }

    public void Deactivate() => IsActive = false;
}
