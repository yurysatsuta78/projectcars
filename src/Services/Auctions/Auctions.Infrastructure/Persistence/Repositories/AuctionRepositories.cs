using Auctions.Domain.Entities;
using Auctions.Domain.Enums;
using Auctions.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Auctions.Infrastructure.Persistence.Repositories;

public sealed class AuctionLotRepository(AuctionsDbContext dbContext) : IAuctionLotRepository
{
    public Task<AuctionLot?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.AuctionLots.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public Task<AuctionLot?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.AuctionLots
            .Include(l => l.Generation)
            .Include(l => l.City)
            .Include(l => l.Seller)
            .Include(l => l.CurrentWinner)
            .Include(l => l.Images)
            .Include(l => l.Bids).ThenInclude(b => b.Bidder)
            .Include(l => l.Questions).ThenInclude(q => q.Author)
            .Include(l => l.Disputes)
            .AsSplitQuery()
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public Task<Bid?> GetBidByIdAsync(Guid bidId, CancellationToken cancellationToken = default) =>
        dbContext.Bids.FirstOrDefaultAsync(b => b.Id == bidId, cancellationToken);

    public async Task<(IReadOnlyList<AuctionLot> Items, int TotalCount)> GetPagedAsync(
        AuctionLotFilter filter,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.AuctionLots
            .AsNoTracking()
            .Include(l => l.Generation)
            .Include(l => l.City)
            .Include(l => l.Seller)
            .Include(l => l.CurrentWinner)
            .Include(l => l.Images)
            .AsSplitQuery()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Tab))
        {
            query = filter.Tab.Trim().ToLowerInvariant() switch
            {
                "active" => query.Where(l => l.Status == AuctionStatus.Active),
                "scheduled" => query.Where(l => l.Status == AuctionStatus.Scheduled),
                "completed" => query.Where(l =>
                    l.Status == AuctionStatus.Completed ||
                    l.Status == AuctionStatus.PendingConfirmation ||
                    l.Status == AuctionStatus.ReserveNotMet ||
                    l.Status == AuctionStatus.NoBids ||
                    l.Status == AuctionStatus.Cancelled ||
                    l.Status == AuctionStatus.CancelledByBuyer ||
                    l.Status == AuctionStatus.CancelledBySeller ||
                    l.Status == AuctionStatus.Disputed),
                "public" => query.Where(l =>
                    l.Status != AuctionStatus.PendingSellerDeposit &&
                    l.Status != AuctionStatus.PendingModeration &&
                    l.Status != AuctionStatus.Rejected),
                "pending_moderation" => query.Where(l => l.Status == AuctionStatus.PendingModeration),
                "disputed" => query.Where(l => l.Status == AuctionStatus.Disputed),
                _ => query
            };
        }

        if (filter.SellerId.HasValue)
        {
            query = query.Where(l => l.SellerId == filter.SellerId.Value);
        }

        if (filter.BidderId.HasValue)
        {
            var bidderId = filter.BidderId.Value;
            query = query.Where(l => l.Bids.Any(b => b.BidderId == bidderId));
        }

        if (filter.BrandId.HasValue)
        {
            query = query.Where(l => l.Generation != null && l.Generation.BrandId == filter.BrandId.Value);
        }

        if (filter.ModelId.HasValue)
        {
            query = query.Where(l => l.Generation != null && l.Generation.ModelId == filter.ModelId.Value);
        }

        if (filter.GenerationId.HasValue)
        {
            query = query.Where(l => l.GenerationId == filter.GenerationId.Value);
        }

        if (filter.RegionId.HasValue)
        {
            query = query.Where(l => l.City != null && l.City.RegionId == filter.RegionId.Value);
        }

        if (filter.CityId.HasValue)
        {
            query = query.Where(l => l.CityId == filter.CityId.Value);
        }

        if (filter.MinYear.HasValue)
        {
            query = query.Where(l => l.ProdYear >= filter.MinYear.Value);
        }

        if (filter.MaxYear.HasValue)
        {
            query = query.Where(l => l.ProdYear <= filter.MaxYear.Value);
        }

        if (filter.MinCurrentPrice.HasValue)
        {
            query = query.Where(l => l.CurrentPrice >= filter.MinCurrentPrice.Value);
        }

        if (filter.MaxCurrentPrice.HasValue)
        {
            query = query.Where(l => l.CurrentPrice <= filter.MaxCurrentPrice.Value);
        }

        if (filter.MaxMileage.HasValue)
        {
            query = query.Where(l => l.Mileage <= filter.MaxMileage.Value);
        }

        if (filter.MinEngineVolume.HasValue)
        {
            query = query.Where(l => l.EngineVolume >= filter.MinEngineVolume.Value);
        }

        if (filter.MaxEngineVolume.HasValue)
        {
            query = query.Where(l => l.EngineVolume <= filter.MaxEngineVolume.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.TransmissionType))
        {
            var val = filter.TransmissionType.Trim();
            query = query.Where(l => l.TransmissionType == val);
        }

        if (!string.IsNullOrWhiteSpace(filter.BodyType))
        {
            var val = filter.BodyType.Trim();
            query = query.Where(l => l.BodyType == val);
        }

        if (!string.IsNullOrWhiteSpace(filter.EngineType))
        {
            var val = filter.EngineType.Trim();
            query = query.Where(l => l.EngineType == val);
        }

        if (!string.IsNullOrWhiteSpace(filter.DriveTrain))
        {
            var val = filter.DriveTrain.Trim();
            query = query.Where(l => l.DriveTrain == val);
        }

        if (!string.IsNullOrWhiteSpace(filter.Color))
        {
            var val = filter.Color.Trim();
            query = query.Where(l => l.Color == val);
        }

        if (!string.IsNullOrWhiteSpace(filter.CarState))
        {
            var val = filter.CarState.Trim();
            query = query.Where(l => l.CarState == val);
        }

        if (filter.RequiredOptions is { Count: > 0 })
        {
            foreach (var opt in filter.RequiredOptions)
            {
                query = opt.Trim().ToLowerInvariant() switch
                {
                    "towbar" => query.Where(l => l.Options.TowBar),
                    "roofrails" => query.Where(l => l.Options.RoofRails),
                    "sunroof" => query.Where(l => l.Options.SunRoof),
                    "panoramicroof" => query.Where(l => l.Options.PanoramicRoof),
                    "rainsensor" => query.Where(l => l.Options.RainSensor),
                    "rearviewcamera" => query.Where(l => l.Options.RearViewCamera),
                    "parkingsensors" => query.Where(l => l.Options.ParkingSensors),
                    "blindspotsensor" => query.Where(l => l.Options.BlindSpotSensor),
                    "heatedseats" => query.Where(l => l.Options.HeatedSeats),
                    "heatedwindshield" => query.Where(l => l.Options.HeatedWindshield),
                    "heatedmirrors" => query.Where(l => l.Options.HeatedMirrors),
                    "heatedsteeringwheel" => query.Where(l => l.Options.HeatedSteeringWheel),
                    "autonomousheater" => query.Where(l => l.Options.AutonomousHeater),
                    "climatecontrol" => query.Where(l => l.Options.ClimateControl),
                    "airconditioner" => query.Where(l => l.Options.AirConditioner),
                    "cruisecontrol" => query.Where(l => l.Options.CruiseControl),
                    "steeringwheelmultimedia" => query.Where(l => l.Options.SteeringWheelMultimedia),
                    "electricseats" => query.Where(l => l.Options.ElectricSeats),
                    "frontelectrowindows" => query.Where(l => l.Options.FrontElectroWindows),
                    "rearelectrowindows" => query.Where(l => l.Options.RearElectroWindows),
                    "airbags" => query.Where(l => l.Options.AirBags),
                    "istradable" => query.Where(l => l.Options.IsTradable),
                    "isregistered" => query.Where(l => l.Options.IsRegistered),
                    "abs" => query.Where(l => l.Options.Abs),
                    "esp" => query.Where(l => l.Options.Esp),
                    "asr" => query.Where(l => l.Options.Asr),
                    "immobilizer" => query.Where(l => l.Options.Immobilizer),
                    "signaling" => query.Where(l => l.Options.Signaling),
                    _ => query
                };
            }
        }

        if (filter.NoReserveOnly == true)
        {
            query = query.Where(l => l.ReservePrice == null);
        }

        if (filter.VinVerifiedOnly == true)
        {
            query = query.Where(l => l.IsVinVerified);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{filter.Search.Trim()}%";
            query = query.Where(l =>
                (l.Generation != null &&
                 (EF.Functions.ILike(l.Generation.BrandName, pattern) ||
                  EF.Functions.ILike(l.Generation.ModelName, pattern) ||
                  EF.Functions.ILike(l.Generation.GenerationName, pattern))) ||
                (l.Vin != null && EF.Functions.ILike(l.Vin, pattern)) ||
                EF.Functions.ILike(l.Description, pattern));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        query = (filter.SortBy ?? "ending_soon").Trim().ToLowerInvariant() switch
        {
            "newest" => query.OrderByDescending(l => l.CreatedAtUtc),
            "price_asc" => query.OrderBy(l => l.CurrentPrice),
            "price_desc" => query.OrderByDescending(l => l.CurrentPrice),
            "bids_desc" => query.OrderByDescending(l => l.BidCount).ThenBy(l => l.EndsAtUtc),
            _ => query.OrderBy(l => l.EndsAtUtc)
        };

        var items = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<Guid>> GetDistinctAcceptedBidderIdsAsync(
        Guid lotId,
        CancellationToken cancellationToken = default) =>
        await dbContext.BidderLotDeposits
            .AsNoTracking()
            .Where(d => d.LotId == lotId && d.IsActive)
            .Select(d => d.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AuctionLot>> GetScheduledToStartAsync(
        DateTime nowUtc,
        CancellationToken cancellationToken = default) =>
        await dbContext.AuctionLots
            .Where(l => l.Status == AuctionStatus.Scheduled && l.StartsAtUtc <= nowUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AuctionLot>> GetExpiredActiveAsync(
        DateTime nowUtc,
        CancellationToken cancellationToken = default) =>
        await dbContext.AuctionLots
            .Where(l => l.Status == AuctionStatus.Active && l.EndsAtUtc <= nowUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AuctionLot>> GetExpiredReserveDecisionsAsync(
        DateTime nowUtc,
        CancellationToken cancellationToken = default) =>
        await dbContext.AuctionLots
            .Where(l => l.Status == AuctionStatus.ReserveNotMet &&
                        l.ReserveDecisionDeadlineUtc != null &&
                        l.ReserveDecisionDeadlineUtc <= nowUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AuctionLot>> GetExpiredConfirmationsAsync(
        DateTime nowUtc,
        CancellationToken cancellationToken = default) =>
        await dbContext.AuctionLots
            .Include(l => l.Disputes)
            .Where(l => l.Status == AuctionStatus.PendingConfirmation &&
                        l.ConfirmationDeadlineUtc != null &&
                        l.ConfirmationDeadlineUtc <= nowUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AuctionLot>> GetLotsWithExpiredVinPlatesAsync(
        DateTime cutoffUtc,
        CancellationToken cancellationToken = default) =>
        await dbContext.AuctionLots
            .Where(l => l.VinPlateImageUrl != null &&
                        l.ModeratedAtUtc != null &&
                        l.ModeratedAtUtc <= cutoffUtc)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(AuctionLot lot, CancellationToken cancellationToken = default) =>
        await dbContext.AuctionLots.AddAsync(lot, cancellationToken);

    public async Task AddBidAsync(Bid bid, CancellationToken cancellationToken = default) =>
        await dbContext.Bids.AddAsync(bid, cancellationToken);

    public async Task AddQuestionAsync(LotQuestion question, CancellationToken cancellationToken = default) =>
        await dbContext.LotQuestions.AddAsync(question, cancellationToken);

    public async Task AddDisputeAsync(AuctionDispute dispute, CancellationToken cancellationToken = default) =>
        await dbContext.AuctionDisputes.AddAsync(dispute, cancellationToken);
}

public sealed class BidderLotDepositRepository(AuctionsDbContext dbContext) : IBidderLotDepositRepository
{
    public Task<bool> HasActiveDepositAsync(Guid lotId, Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.BidderLotDeposits.AnyAsync(
            d => d.LotId == lotId && d.UserId == userId && d.IsActive,
            cancellationToken);

    public Task<BidderLotDeposit?> GetByLotAndUserAsync(Guid lotId, Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.BidderLotDeposits.FirstOrDefaultAsync(
            d => d.LotId == lotId && d.UserId == userId,
            cancellationToken);

    public async Task AddAsync(BidderLotDeposit deposit, CancellationToken cancellationToken = default) =>
        await dbContext.BidderLotDeposits.AddAsync(deposit, cancellationToken);

    public async Task DeactivateByLotAsync(Guid lotId, CancellationToken cancellationToken = default)
    {
        var deposits = await dbContext.BidderLotDeposits
            .Where(d => d.LotId == lotId && d.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var d in deposits)
        {
            d.Deactivate();
        }
    }
}

public sealed class AuctionReferenceRepository(AuctionsDbContext dbContext) : IAuctionReferenceRepository
{
    public Task<GenerationReplica?> GetGenerationAsync(Guid generationId, CancellationToken cancellationToken = default) =>
        dbContext.Generations.FirstOrDefaultAsync(g => g.Id == generationId, cancellationToken);

    public Task<CityReplica?> GetCityAsync(Guid cityId, CancellationToken cancellationToken = default) =>
        dbContext.Cities.FirstOrDefaultAsync(c => c.Id == cityId, cancellationToken);

    public Task<UserReplica?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public async Task<IReadOnlyList<UserReplica>> GetBannedUsersAsync(
        DateTime nowUtc,
        CancellationToken cancellationToken = default) =>
        await dbContext.Users
            .AsNoTracking()
            .Where(u => u.AuctionBannedUntilUtc != null && u.AuctionBannedUntilUtc > nowUtc)
            .OrderBy(u => u.AuctionBannedUntilUtc)
            .ToListAsync(cancellationToken);

    public async Task UpsertUserAsync(UserReplica user, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == user.Id, cancellationToken);
        if (existing is null)
        {
            await dbContext.Users.AddAsync(user, cancellationToken);
        }
    }
}
