using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Domain;
using Listings.Application.DTOs;
using Listings.Domain.Enums;
using Listings.Domain.Errors;
using Listings.Domain.Repositories;

namespace Listings.Application.Features.Cars;

public sealed record GetCarByIdQuery(Guid Id, Guid? ActorUserId = null, bool IsAdmin = false) : IQuery<CarDto>;

public sealed class GetCarByIdQueryHandler(
    ICarRepository carRepository,
    IUnitOfWork unitOfWork)
    : IQueryHandler<GetCarByIdQuery, CarDto>
{
    public async Task<Result<CarDto>> Handle(GetCarByIdQuery request, CancellationToken cancellationToken)
    {
        var car = await carRepository.GetByIdAsync(request.Id, includeDetails: true, cancellationToken);
        if (car is null)
        {
            return ListingsErrors.CarNotFound;
        }

        if (car.Status == CarStatus.Hidden && car.SellerId != request.ActorUserId && !request.IsAdmin)
        {
            return ListingsErrors.CarNotFound;
        }

        car.IncrementViews();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return CarMapper.ToDto(car);
    }
}

public sealed record GetActiveCarsCountQuery : IQuery<int>;

public sealed class GetActiveCarsCountQueryHandler(ICarRepository carRepository)
    : IQueryHandler<GetActiveCarsCountQuery, int>
{
    public async Task<Result<int>> Handle(GetActiveCarsCountQuery request, CancellationToken cancellationToken) =>
        await carRepository.CountActiveAsync(cancellationToken);
}

public sealed record GetMyCarsQuery(Guid SellerId) : IQuery<IReadOnlyList<CarDto>>;

public sealed class GetMyCarsQueryHandler(ICarRepository carRepository)
    : IQueryHandler<GetMyCarsQuery, IReadOnlyList<CarDto>>
{
    public async Task<Result<IReadOnlyList<CarDto>>> Handle(GetMyCarsQuery request, CancellationToken cancellationToken)
    {
        var cars = await carRepository.GetBySellerIdAsync(request.SellerId, cancellationToken);
        return cars.Select(CarMapper.ToDto).ToArray();
    }
}

public sealed record SearchCarsQuery(CarSearchCriteria Criteria) : IQuery<PagedResult<CarDto>>;

public sealed class SearchCarsQueryHandler(ICarRepository carRepository)
    : IQueryHandler<SearchCarsQuery, PagedResult<CarDto>>
{
    public async Task<Result<PagedResult<CarDto>>> Handle(SearchCarsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Criteria.Page);
        var pageSize = Math.Clamp(request.Criteria.PageSize, 1, 100);
        var normalizedCriteria = request.Criteria with { Page = page, PageSize = pageSize };

        var (items, totalCount) = await carRepository.SearchAsync(normalizedCriteria, cancellationToken);
        var dtos = items.Select(CarMapper.ToDto).ToArray();

        return new PagedResult<CarDto>(dtos, totalCount, page, pageSize);
    }
}
