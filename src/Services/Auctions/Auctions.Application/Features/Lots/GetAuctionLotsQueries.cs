using Auctions.Application.DTOs;
using Auctions.Domain.Errors;
using Auctions.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Domain;

namespace Auctions.Application.Features.Lots;

public sealed record GetAuctionLotsQuery(AuctionLotFilter Filter) : IQuery<PagedResult<AuctionLotSummaryDto>>;

public sealed class GetAuctionLotsQueryHandler(
    IAuctionLotRepository lotRepository,
    IFileUrlResolver urlResolver) : IQueryHandler<GetAuctionLotsQuery, PagedResult<AuctionLotSummaryDto>>
{
    public async Task<Result<PagedResult<AuctionLotSummaryDto>>> Handle(
        GetAuctionLotsQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Filter.Page);
        var pageSize = Math.Clamp(request.Filter.PageSize, 1, 50);
        var normalizedFilter = request.Filter with { Page = page, PageSize = pageSize };

        var (items, totalCount) = await lotRepository.GetPagedAsync(normalizedFilter, cancellationToken);
        var dtos = items.Select(l => AuctionDtoMapper.ToSummary(l, urlResolver)).ToList();

        return new PagedResult<AuctionLotSummaryDto>(dtos, totalCount, page, pageSize);
    }
}

public sealed record GetAuctionLotByIdQuery(
    Guid LotId,
    Guid? ViewerUserId,
    bool IsAdmin) : IQuery<AuctionLotDetailDto>;

public sealed class GetAuctionLotByIdQueryHandler(
    IAuctionLotRepository lotRepository,
    IBidderLotDepositRepository depositRepository,
    IFileUrlResolver urlResolver) : IQueryHandler<GetAuctionLotByIdQuery, AuctionLotDetailDto>
{
    public async Task<Result<AuctionLotDetailDto>> Handle(
        GetAuctionLotByIdQuery request,
        CancellationToken cancellationToken)
    {
        var lot = await lotRepository.GetByIdWithDetailsAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        var hasActiveDeposit = request.ViewerUserId.HasValue &&
                               await depositRepository.HasActiveDepositAsync(lot.Id, request.ViewerUserId.Value, cancellationToken);

        return AuctionDtoMapper.ToDetail(lot, request.ViewerUserId, request.IsAdmin, hasActiveDeposit, urlResolver);
    }
}
