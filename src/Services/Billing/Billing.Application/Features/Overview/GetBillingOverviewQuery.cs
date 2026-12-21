using Billing.Application.DTOs;
using Billing.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace Billing.Application.Features.Overview;

public sealed record GetBillingOverviewQuery(Guid UserId) : IQuery<BillingOverviewDto>;

public sealed class GetBillingOverviewQueryHandler(
    IUserBillingProfileRepository profileRepository,
    IDepositHoldRepository depositHoldRepository) : IQueryHandler<GetBillingOverviewQuery, BillingOverviewDto>
{
    public async Task<Result<BillingOverviewDto>> Handle(
        GetBillingOverviewQuery request,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var profile = await profileRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var activeHolds = await depositHoldRepository.GetActiveHoldsByUserAsync(request.UserId, cancellationToken);

        var holdDtos = activeHolds
            .Select(h => new ActiveDepositHoldDto(
                h.Id,
                h.LotId,
                h.Role.ToString(),
                h.Amount,
                h.Currency,
                h.CardLast4,
                h.CreatedAtUtc))
            .ToList();

        return new BillingOverviewDto(
            UserId: request.UserId,
            TotalFrozenAmount: holdDtos.Sum(h => h.Amount),
            Currency: "USD",
            AuctionBannedUntilUtc: profile?.AuctionBannedUntilUtc,
            BanReason: profile?.BanReason,
            IsAuctionBanned: profile?.IsAuctionBanned(nowUtc) ?? false,
            ActiveHolds: holdDtos);
    }
}
