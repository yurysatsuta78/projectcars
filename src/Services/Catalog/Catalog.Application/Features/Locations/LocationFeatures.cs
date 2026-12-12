using BuildingBlocks.Application.Caching;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using Catalog.Application.Abstractions;
using Catalog.Application.DTOs;
using Catalog.Domain.Entities;
using Catalog.Domain.Errors;
using Catalog.Domain.Repositories;
using FluentValidation;

namespace Catalog.Application.Features.Locations;

public sealed record GetAllRegionsQuery : IQuery<IReadOnlyList<RegionDto>>;

public sealed class GetAllRegionsQueryHandler(
    IRegionRepository regionRepository,
    ICacheService cacheService)
    : IQueryHandler<GetAllRegionsQuery, IReadOnlyList<RegionDto>>
{
    public async Task<Result<IReadOnlyList<RegionDto>>> Handle(
        GetAllRegionsQuery request,
        CancellationToken cancellationToken)
    {
        var cached = await cacheService.GetAsync<List<RegionDto>>(CatalogCacheKeys.RegionsAll, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var regions = await regionRepository.GetAllAsync(cancellationToken);
        var dtos = regions.Select(r => new RegionDto(r.Id, r.Name)).ToList();

        await cacheService.SetAsync(CatalogCacheKeys.RegionsAll, dtos, TimeSpan.FromMinutes(30), cancellationToken);
        return dtos;
    }
}

public sealed record CreateRegionCommand(string Name) : ICommand<RegionDto>;

public sealed class CreateRegionCommandValidator : AbstractValidator<CreateRegionCommand>
{
    public CreateRegionCommandValidator() => RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
}

public sealed class CreateRegionCommandHandler(
    IRegionRepository regionRepository,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<CreateRegionCommand, RegionDto>
{
    public async Task<Result<RegionDto>> Handle(CreateRegionCommand request, CancellationToken cancellationToken)
    {
        if (await regionRepository.ExistsByNameAsync(request.Name.Trim(), cancellationToken: cancellationToken))
        {
            return CatalogErrors.RegionAlreadyExists;
        }

        var region = Region.Create(request.Name);
        await regionRepository.AddAsync(region, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(CatalogCacheKeys.RegionsAll, cancellationToken);
        await eventPublisher.PublishAsync(new RegionUpsertedEvent(region.Id, region.Name), cancellationToken);

        return new RegionDto(region.Id, region.Name);
    }
}

public sealed record UpdateRegionCommand(Guid Id, string Name) : ICommand<RegionDto>;

public sealed class UpdateRegionCommandValidator : AbstractValidator<UpdateRegionCommand>
{
    public UpdateRegionCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
    }
}

public sealed class UpdateRegionCommandHandler(
    IRegionRepository regionRepository,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<UpdateRegionCommand, RegionDto>
{
    public async Task<Result<RegionDto>> Handle(UpdateRegionCommand request, CancellationToken cancellationToken)
    {
        var region = await regionRepository.GetByIdAsync(request.Id, cancellationToken);
        if (region is null)
        {
            return CatalogErrors.RegionNotFound;
        }

        if (await regionRepository.ExistsByNameAsync(request.Name.Trim(), excludeId: region.Id, cancellationToken))
        {
            return CatalogErrors.RegionAlreadyExists;
        }

        region.Update(request.Name);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(CatalogCacheKeys.RegionsAll, cancellationToken);
        await eventPublisher.PublishAsync(new RegionUpsertedEvent(region.Id, region.Name), cancellationToken);

        return new RegionDto(region.Id, region.Name);
    }
}

public sealed record DeleteRegionCommand(Guid Id) : ICommand;

public sealed class DeleteRegionCommandHandler(
    IRegionRepository regionRepository,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<DeleteRegionCommand>
{
    public async Task<Result> Handle(DeleteRegionCommand request, CancellationToken cancellationToken)
    {
        var region = await regionRepository.GetByIdAsync(request.Id, cancellationToken);
        if (region is null)
        {
            return CatalogErrors.RegionNotFound;
        }

        regionRepository.Remove(region);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(CatalogCacheKeys.RegionsAll, cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.CitiesAll, cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.CitiesByRegion(region.Id), cancellationToken);
        await eventPublisher.PublishAsync(new RegionDeletedEvent(region.Id), cancellationToken);

        return Result.Success();
    }
}

public sealed record GetCitiesQuery(Guid? RegionId = null) : IQuery<IReadOnlyList<CityDto>>;

public sealed class GetCitiesQueryHandler(
    ICityRepository cityRepository,
    ICacheService cacheService)
    : IQueryHandler<GetCitiesQuery, IReadOnlyList<CityDto>>
{
    public async Task<Result<IReadOnlyList<CityDto>>> Handle(
        GetCitiesQuery request,
        CancellationToken cancellationToken)
    {
        var cacheKey = request.RegionId.HasValue
            ? CatalogCacheKeys.CitiesByRegion(request.RegionId.Value)
            : CatalogCacheKeys.CitiesAll;

        var cached = await cacheService.GetAsync<List<CityDto>>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var cities = await cityRepository.GetAllAsync(request.RegionId, cancellationToken);
        var dtos = cities.Select(c => new CityDto(c.Id, c.Name, c.RegionId)).ToList();

        await cacheService.SetAsync(cacheKey, dtos, TimeSpan.FromMinutes(30), cancellationToken);
        return dtos;
    }
}

public sealed record CreateCityCommand(string Name, Guid RegionId) : ICommand<CityDto>;

public sealed class CreateCityCommandValidator : AbstractValidator<CreateCityCommand>
{
    public CreateCityCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
        RuleFor(x => x.RegionId).NotEmpty();
    }
}

public sealed class CreateCityCommandHandler(
    IRegionRepository regionRepository,
    ICityRepository cityRepository,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<CreateCityCommand, CityDto>
{
    public async Task<Result<CityDto>> Handle(CreateCityCommand request, CancellationToken cancellationToken)
    {
        var region = await regionRepository.GetByIdAsync(request.RegionId, cancellationToken);
        if (region is null)
        {
            return CatalogErrors.RegionNotFound;
        }

        if (await cityRepository.ExistsByNameAsync(request.RegionId, request.Name.Trim(), cancellationToken: cancellationToken))
        {
            return CatalogErrors.CityAlreadyExists;
        }

        var city = City.Create(request.Name, request.RegionId);
        await cityRepository.AddAsync(city, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(CatalogCacheKeys.CitiesAll, cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.CitiesByRegion(city.RegionId), cancellationToken);
        await eventPublisher.PublishAsync(new CityUpsertedEvent(city.Id, city.RegionId, city.Name, region.Name), cancellationToken);

        return new CityDto(city.Id, city.Name, city.RegionId);
    }
}

public sealed record UpdateCityCommand(Guid Id, string Name, Guid RegionId) : ICommand<CityDto>;

public sealed class UpdateCityCommandValidator : AbstractValidator<UpdateCityCommand>
{
    public UpdateCityCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
        RuleFor(x => x.RegionId).NotEmpty();
    }
}

public sealed class UpdateCityCommandHandler(
    IRegionRepository regionRepository,
    ICityRepository cityRepository,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<UpdateCityCommand, CityDto>
{
    public async Task<Result<CityDto>> Handle(UpdateCityCommand request, CancellationToken cancellationToken)
    {
        var city = await cityRepository.GetByIdAsync(request.Id, cancellationToken);
        if (city is null)
        {
            return CatalogErrors.CityNotFound;
        }

        var region = await regionRepository.GetByIdAsync(request.RegionId, cancellationToken);
        if (region is null)
        {
            return CatalogErrors.RegionNotFound;
        }

        if (await cityRepository.ExistsByNameAsync(request.RegionId, request.Name.Trim(), excludeId: city.Id, cancellationToken))
        {
            return CatalogErrors.CityAlreadyExists;
        }

        var oldRegionId = city.RegionId;
        city.Update(request.Name, request.RegionId);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(CatalogCacheKeys.CitiesAll, cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.CitiesByRegion(oldRegionId), cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.CitiesByRegion(city.RegionId), cancellationToken);
        await eventPublisher.PublishAsync(new CityUpsertedEvent(city.Id, city.RegionId, city.Name, region.Name), cancellationToken);

        return new CityDto(city.Id, city.Name, city.RegionId);
    }
}

public sealed record DeleteCityCommand(Guid Id) : ICommand;

public sealed class DeleteCityCommandHandler(
    ICityRepository cityRepository,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<DeleteCityCommand>
{
    public async Task<Result> Handle(DeleteCityCommand request, CancellationToken cancellationToken)
    {
        var city = await cityRepository.GetByIdAsync(request.Id, cancellationToken);
        if (city is null)
        {
            return CatalogErrors.CityNotFound;
        }

        cityRepository.Remove(city);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(CatalogCacheKeys.CitiesAll, cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.CitiesByRegion(city.RegionId), cancellationToken);
        await eventPublisher.PublishAsync(new CityDeletedEvent(city.Id), cancellationToken);

        return Result.Success();
    }
}
