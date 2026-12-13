using BuildingBlocks.Application.Caching;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using Catalog.Application.Abstractions;
using Catalog.Application.DTOs;
using Catalog.Domain.Entities;
using Catalog.Domain.Errors;
using Catalog.Domain.Repositories;
using FluentValidation;

namespace Catalog.Application.Features.Models;

public sealed record GetModelsQuery(Guid? BrandId = null) : IQuery<IReadOnlyList<ModelDto>>;

public sealed class GetModelsQueryHandler(
    IModelRepository modelRepository,
    ICacheService cacheService)
    : IQueryHandler<GetModelsQuery, IReadOnlyList<ModelDto>>
{
    public async Task<Result<IReadOnlyList<ModelDto>>> Handle(
        GetModelsQuery request,
        CancellationToken cancellationToken)
    {
        var cacheKey = request.BrandId.HasValue
            ? CatalogCacheKeys.ModelsByBrand(request.BrandId.Value)
            : CatalogCacheKeys.ModelsAll;

        var cached = await cacheService.GetAsync<List<ModelDto>>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var models = await modelRepository.GetAllAsync(request.BrandId, cancellationToken);
        var dtos = models.Select(m => new ModelDto(m.Id, m.Name, m.BrandId)).ToList();

        await cacheService.SetAsync(cacheKey, dtos, TimeSpan.FromMinutes(30), cancellationToken);
        return dtos;
    }
}

public sealed record CreateModelCommand(string Name, Guid BrandId) : ICommand<ModelDto>;

public sealed class CreateModelCommandValidator : AbstractValidator<CreateModelCommand>
{
    public CreateModelCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.BrandId).NotEmpty();
    }
}

public sealed class CreateModelCommandHandler(
    IBrandRepository brandRepository,
    IModelRepository modelRepository,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<CreateModelCommand, ModelDto>
{
    public async Task<Result<ModelDto>> Handle(
        CreateModelCommand request,
        CancellationToken cancellationToken)
    {
        var brand = await brandRepository.GetByIdAsync(request.BrandId, cancellationToken);
        if (brand is null)
        {
            return CatalogErrors.BrandNotFound;
        }

        if (await modelRepository.ExistsByNameAsync(request.BrandId, request.Name.Trim(), cancellationToken: cancellationToken))
        {
            return CatalogErrors.ModelAlreadyExists;
        }

        var model = Model.Create(request.Name, request.BrandId);
        await modelRepository.AddAsync(model, cancellationToken);
        await eventPublisher.PublishAsync(new ModelUpsertedEvent(model.Id, model.BrandId, model.Name), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(CatalogCacheKeys.ModelsAll, cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.ModelsByBrand(model.BrandId), cancellationToken);

        return new ModelDto(model.Id, model.Name, model.BrandId);
    }
}

public sealed record UpdateModelCommand(Guid Id, string Name) : ICommand<ModelDto>;

public sealed class UpdateModelCommandValidator : AbstractValidator<UpdateModelCommand>
{
    public UpdateModelCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}

public sealed class UpdateModelCommandHandler(
    IModelRepository modelRepository,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<UpdateModelCommand, ModelDto>
{
    public async Task<Result<ModelDto>> Handle(
        UpdateModelCommand request,
        CancellationToken cancellationToken)
    {
        var model = await modelRepository.GetByIdAsync(request.Id, cancellationToken);
        if (model is null)
        {
            return CatalogErrors.ModelNotFound;
        }

        if (await modelRepository.ExistsByNameAsync(model.BrandId, request.Name.Trim(), excludeId: model.Id, cancellationToken))
        {
            return CatalogErrors.ModelAlreadyExists;
        }

        model.Update(request.Name);
        await eventPublisher.PublishAsync(new ModelUpsertedEvent(model.Id, model.BrandId, model.Name), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(CatalogCacheKeys.ModelsAll, cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.ModelsByBrand(model.BrandId), cancellationToken);

        return new ModelDto(model.Id, model.Name, model.BrandId);
    }
}

public sealed record DeleteModelCommand(Guid Id) : ICommand;

public sealed class DeleteModelCommandHandler(
    IModelRepository modelRepository,
    IFileStorageService fileStorage,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<DeleteModelCommand>
{
    public async Task<Result> Handle(DeleteModelCommand request, CancellationToken cancellationToken)
    {
        var model = await modelRepository.GetByIdWithGenerationsAsync(request.Id, cancellationToken);
        if (model is null)
        {
            return CatalogErrors.ModelNotFound;
        }

        var generationImageUrls = model.Generations
            .Select(g => g.ImageUrl)
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .ToList();

        modelRepository.Remove(model);
        await eventPublisher.PublishAsync(new ModelDeletedEvent(model.Id), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var imageUrl in generationImageUrls)
        {
            await fileStorage.DeleteAsync(imageUrl!, cancellationToken);
        }

        await cacheService.RemoveAsync(CatalogCacheKeys.ModelsAll, cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.ModelsByBrand(model.BrandId), cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.GenerationsAll, cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.GenerationsByModel(model.Id), cancellationToken);

        return Result.Success();
    }
}
