using Auctions.Domain.Entities;
using Auctions.Domain.Enums;

namespace Auctions.Domain.Repositories;

public sealed record AuctionLotFilter(
    string? Tab, // active | scheduled | completed | all | pending_moderation | disputed
    Guid? BrandId = null,
    Guid? ModelId = null,
    Guid? GenerationId = null,
    Guid? RegionId = null,
    Guid? CityId = null,
    int? MinYear = null,
    int? MaxYear = null,
    decimal? MinCurrentPrice = null,
    decimal? MaxCurrentPrice = null,
    int? MaxMileage = null,
    double? MinEngineVolume = null,
    double? MaxEngineVolume = null,
    string? TransmissionType = null,
    string? BodyType = null,
    string? EngineType = null,
    string? DriveTrain = null,
    string? Color = null,
    string? CarState = null,
    IReadOnlyList<string>? RequiredOptions = null,
    bool? NoReserveOnly = null,
    bool? VinVerifiedOnly = null,
    string? Search = null,
    string? SortBy = null, // ending_soon | newest | price_asc | price_desc | bids_desc
    Guid? SellerId = null,
    Guid? BidderId = null,
    int Page = 1,
    int PageSize = 12);

public interface IAuctionLotRepository
{
    Task<AuctionLot?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AuctionLot?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Bid?> GetBidByIdAsync(Guid bidId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<AuctionLot> Items, int TotalCount)> GetPagedAsync(
        AuctionLotFilter filter,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetDistinctAcceptedBidderIdsAsync(Guid lotId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuctionLot>> GetScheduledToStartAsync(DateTime nowUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuctionLot>> GetExpiredActiveAsync(DateTime nowUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuctionLot>> GetExpiredReserveDecisionsAsync(DateTime nowUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuctionLot>> GetExpiredConfirmationsAsync(DateTime nowUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuctionLot>> GetLotsWithExpiredVinPlatesAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default);
    Task AddAsync(AuctionLot lot, CancellationToken cancellationToken = default);
    Task AddBidAsync(Bid bid, CancellationToken cancellationToken = default);
    Task AddQuestionAsync(LotQuestion question, CancellationToken cancellationToken = default);
    Task AddDisputeAsync(AuctionDispute dispute, CancellationToken cancellationToken = default);
}

public interface IBidderLotDepositRepository
{
    Task<bool> HasActiveDepositAsync(Guid lotId, Guid userId, CancellationToken cancellationToken = default);
    Task<BidderLotDeposit?> GetByLotAndUserAsync(Guid lotId, Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(BidderLotDeposit deposit, CancellationToken cancellationToken = default);
    Task DeactivateByLotAsync(Guid lotId, CancellationToken cancellationToken = default);
}

public interface IAuctionReferenceRepository
{
    Task<GenerationReplica?> GetGenerationAsync(Guid generationId, CancellationToken cancellationToken = default);
    Task<CityReplica?> GetCityAsync(Guid cityId, CancellationToken cancellationToken = default);
    Task<UserReplica?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserReplica>> GetBannedUsersAsync(DateTime nowUtc, CancellationToken cancellationToken = default);
    Task UpsertUserAsync(UserReplica user, CancellationToken cancellationToken = default);
}
