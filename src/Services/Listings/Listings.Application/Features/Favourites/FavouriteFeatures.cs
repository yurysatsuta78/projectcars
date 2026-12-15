using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Domain;
using Listings.Application.DTOs;
using Listings.Domain.Entities;
using Listings.Domain.Enums;
using Listings.Domain.Errors;
using Listings.Domain.Repositories;

namespace Listings.Application.Features.Favourites;

public sealed record AddFavouriteCommand(Guid UserId, Guid CarId) : ICommand;

public sealed class AddFavouriteCommandHandler(
    ICarRepository carRepository,
    IFavouriteRepository favouriteRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<AddFavouriteCommand>
{
    public async Task<Result> Handle(AddFavouriteCommand request, CancellationToken cancellationToken)
    {
        var car = await carRepository.GetByIdAsync(request.CarId, includeDetails: false, cancellationToken);
        if (car is null || car.Status != CarStatus.Active)
        {
            return ListingsErrors.CarNotFound;
        }

        if (await favouriteRepository.ExistsAsync(request.UserId, request.CarId, cancellationToken))
        {
            return ListingsErrors.AlreadyInFavourites;
        }

        await favouriteRepository.AddAsync(new UserFavouriteCar(request.UserId, request.CarId), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

public sealed record RemoveFavouriteCommand(Guid UserId, Guid CarId) : ICommand;

public sealed class RemoveFavouriteCommandHandler(
    IFavouriteRepository favouriteRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RemoveFavouriteCommand>
{
    public async Task<Result> Handle(RemoveFavouriteCommand request, CancellationToken cancellationToken)
    {
        var existing = await favouriteRepository.GetAsync(request.UserId, request.CarId, cancellationToken);
        if (existing is null)
        {
            return ListingsErrors.NotInFavourites;
        }

        favouriteRepository.Remove(existing);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

public sealed record GetUserFavouritesQuery(Guid UserId, int Page = 1, int PageSize = 20) : IQuery<PagedResult<CarDto>>;

public sealed class GetUserFavouritesQueryHandler(
    IFavouriteRepository favouriteRepository,
    IFileUrlResolver urlResolver)
    : IQueryHandler<GetUserFavouritesQuery, PagedResult<CarDto>>
{
    public async Task<Result<PagedResult<CarDto>>> Handle(
        GetUserFavouritesQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (items, totalCount) = await favouriteRepository.GetUserFavouritesAsync(request.UserId, page, pageSize, cancellationToken);
        var dtos = items.Select(c => CarMapper.ToDto(c, urlResolver)).ToArray();

        return new PagedResult<CarDto>(dtos, totalCount, page, pageSize);
    }
}

public sealed record GetUserFavouriteIdsQuery(Guid UserId) : IQuery<IReadOnlyList<Guid>>;

public sealed class GetUserFavouriteIdsQueryHandler(IFavouriteRepository favouriteRepository)
    : IQueryHandler<GetUserFavouriteIdsQuery, IReadOnlyList<Guid>>
{
    public async Task<Result<IReadOnlyList<Guid>>> Handle(
        GetUserFavouriteIdsQuery request,
        CancellationToken cancellationToken)
    {
        var ids = await favouriteRepository.GetUserFavouriteIdsAsync(request.UserId, cancellationToken);
        return Result.Success(ids);
    }
}
