using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Domain;
using FluentValidation;
using Listings.Application.DTOs;
using Listings.Domain.Enums;
using Listings.Domain.Errors;
using Listings.Domain.Repositories;

namespace Listings.Application.Features.Cars;

public sealed record GetCarByIdQuery(Guid Id, Guid? ActorUserId = null, bool IsAdmin = false) : IQuery<CarDto>;

public sealed class GetCarByIdQueryHandler(
    ICarRepository carRepository,
    IFileUrlResolver urlResolver)
    : IQueryHandler<GetCarByIdQuery, CarDto>
{
    public async Task<Result<CarDto>> Handle(GetCarByIdQuery request, CancellationToken cancellationToken)
    {
        var car = await carRepository.GetByIdReadOnlyAsync(request.Id, cancellationToken);
        if (car is null)
        {
            return ListingsErrors.CarNotFound;
        }

        if (car.Status == CarStatus.Hidden && car.SellerId != request.ActorUserId && !request.IsAdmin)
        {
            return ListingsErrors.CarNotFound;
        }

        if (car.Status == CarStatus.Active && car.SellerId != request.ActorUserId && !request.IsAdmin)
        {
            await carRepository.IncrementViewsAsync(car.Id, cancellationToken);
            car.IncrementViews();
        }

        return CarMapper.ToDto(car, urlResolver);
    }
}

public sealed record GetActiveCarsCountQuery : IQuery<int>;

public sealed class GetActiveCarsCountQueryHandler(ICarRepository carRepository)
    : IQueryHandler<GetActiveCarsCountQuery, int>
{
    public async Task<Result<int>> Handle(GetActiveCarsCountQuery request, CancellationToken cancellationToken) =>
        await carRepository.CountActiveAsync(cancellationToken);
}

public sealed record GetMyCarsQuery(Guid SellerId, int Page = 1, int PageSize = 20) : IQuery<PagedResult<CarDto>>;

public sealed class GetMyCarsQueryHandler(
    ICarRepository carRepository,
    IFileUrlResolver urlResolver)
    : IQueryHandler<GetMyCarsQuery, PagedResult<CarDto>>
{
    public async Task<Result<PagedResult<CarDto>>> Handle(GetMyCarsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (items, totalCount) = await carRepository.GetBySellerIdAsync(request.SellerId, page, pageSize, cancellationToken);
        var dtos = items.Select(c => CarMapper.ToDto(c, urlResolver)).ToArray();

        return new PagedResult<CarDto>(dtos, totalCount, page, pageSize);
    }
}

public sealed record SearchCarsQuery(CarSearchCriteria Criteria) : IQuery<PagedResult<CarDto>>;

public sealed class SearchCarsQueryValidator : AbstractValidator<SearchCarsQuery>
{
    public SearchCarsQueryValidator()
    {
        RuleFor(x => x.Criteria).NotNull();
        When(x => x.Criteria is not null, () =>
        {
            RuleFor(x => x.Criteria.MinPrice).GreaterThanOrEqualTo(0).When(x => x.Criteria.MinPrice.HasValue);
            RuleFor(x => x.Criteria.MaxPrice).GreaterThanOrEqualTo(0).When(x => x.Criteria.MaxPrice.HasValue);
            RuleFor(x => x.Criteria.MaxPrice)
                .GreaterThanOrEqualTo(x => x.Criteria.MinPrice!.Value)
                .When(x => x.Criteria.MinPrice.HasValue && x.Criteria.MaxPrice.HasValue)
                .WithMessage("MaxPrice must be greater than or equal to MinPrice.");

            RuleFor(x => x.Criteria.MinEngineVolume).GreaterThanOrEqualTo(0).When(x => x.Criteria.MinEngineVolume.HasValue);
            RuleFor(x => x.Criteria.MaxEngineVolume).GreaterThanOrEqualTo(0).When(x => x.Criteria.MaxEngineVolume.HasValue);
            RuleFor(x => x.Criteria.MaxEngineVolume)
                .GreaterThanOrEqualTo(x => x.Criteria.MinEngineVolume!.Value)
                .When(x => x.Criteria.MinEngineVolume.HasValue && x.Criteria.MaxEngineVolume.HasValue)
                .WithMessage("MaxEngineVolume must be greater than or equal to MinEngineVolume.");

            RuleFor(x => x.Criteria.MinEnginePower).GreaterThanOrEqualTo(0).When(x => x.Criteria.MinEnginePower.HasValue);
            RuleFor(x => x.Criteria.MaxEnginePower).GreaterThanOrEqualTo(0).When(x => x.Criteria.MaxEnginePower.HasValue);
            RuleFor(x => x.Criteria.MaxEnginePower)
                .GreaterThanOrEqualTo(x => x.Criteria.MinEnginePower!.Value)
                .When(x => x.Criteria.MinEnginePower.HasValue && x.Criteria.MaxEnginePower.HasValue)
                .WithMessage("MaxEnginePower must be greater than or equal to MinEnginePower.");

            RuleFor(x => x.Criteria.MinMileage).GreaterThanOrEqualTo(0).When(x => x.Criteria.MinMileage.HasValue);
            RuleFor(x => x.Criteria.MaxMileage).GreaterThanOrEqualTo(0).When(x => x.Criteria.MaxMileage.HasValue);
            RuleFor(x => x.Criteria.MaxMileage)
                .GreaterThanOrEqualTo(x => x.Criteria.MinMileage!.Value)
                .When(x => x.Criteria.MinMileage.HasValue && x.Criteria.MaxMileage.HasValue)
                .WithMessage("MaxMileage must be greater than or equal to MinMileage.");

            RuleFor(x => x.Criteria.MinYear).InclusiveBetween(1900, DateTime.UtcNow.Year + 1).When(x => x.Criteria.MinYear.HasValue);
            RuleFor(x => x.Criteria.MaxYear).InclusiveBetween(1900, DateTime.UtcNow.Year + 1).When(x => x.Criteria.MaxYear.HasValue);
            RuleFor(x => x.Criteria.MaxYear)
                .GreaterThanOrEqualTo(x => x.Criteria.MinYear!.Value)
                .When(x => x.Criteria.MinYear.HasValue && x.Criteria.MaxYear.HasValue)
                .WithMessage("MaxYear must be greater than or equal to MinYear.");

            RuleFor(x => x.Criteria.SearchText)
                .MaximumLength(200)
                .When(x => !string.IsNullOrEmpty(x.Criteria.SearchText));
        });
    }
}

public sealed class SearchCarsQueryHandler(
    ICarRepository carRepository,
    IFileUrlResolver urlResolver)
    : IQueryHandler<SearchCarsQuery, PagedResult<CarDto>>
{
    public async Task<Result<PagedResult<CarDto>>> Handle(SearchCarsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Criteria.Page);
        var pageSize = Math.Clamp(request.Criteria.PageSize, 1, 100);
        var normalizedCriteria = request.Criteria with { Page = page, PageSize = pageSize };

        var (items, totalCount) = await carRepository.SearchAsync(normalizedCriteria, cancellationToken);
        var dtos = items.Select(c => CarMapper.ToDto(c, urlResolver)).ToArray();

        return new PagedResult<CarDto>(dtos, totalCount, page, pageSize);
    }
}

public sealed record GetAllCarsAdminQuery(CarStatus? Status = null, int Page = 1, int PageSize = 20)
    : IQuery<PagedResult<CarDto>>;

public sealed class GetAllCarsAdminQueryHandler(
    ICarRepository carRepository,
    IFileUrlResolver urlResolver)
    : IQueryHandler<GetAllCarsAdminQuery, PagedResult<CarDto>>
{
    public async Task<Result<PagedResult<CarDto>>> Handle(
        GetAllCarsAdminQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (items, totalCount) = await carRepository.GetAllForAdminAsync(request.Status, page, pageSize, cancellationToken);
        var dtos = items.Select(c => CarMapper.ToDto(c, urlResolver)).ToArray();

        return new PagedResult<CarDto>(dtos, totalCount, page, pageSize);
    }
}
