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

namespace Catalog.Application.Features.Generations;

public sealed record GetGenerationsQuery(Guid? ModelId = null) : IQuery<IReadOnlyList<GenerationDto>>;

public sealed class GetGenerationsQueryHandler(
    IGenerationRepository generationRepository,
    ICacheService cacheService,
    IFileUrlResolver urlResolver)
    : IQueryHandler<GetGenerationsQuery, IReadOnlyList<GenerationDto>>
{
    public async Task<Result<IReadOnlyList<GenerationDto>>> Handle(
        GetGenerationsQuery request,
        CancellationToken cancellationToken)
    {
        var cacheKey = request.ModelId.HasValue
            ? CatalogCacheKeys.GenerationsByModel(request.ModelId.Value)
            : CatalogCacheKeys.GenerationsAll;

        var cached = await cacheService.GetAsync<List<GenerationDto>>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached.Select(g => g with { ImageUrl = urlResolver.Resolve(g.ImageUrl) }).ToList();
        }

        var items = await generationRepository.GetAllAsync(request.ModelId, cancellationToken);
        var rawDtos = items.Select(g => new GenerationDto(
            g.Id, g.Name, g.Restyling, g.StartYear, g.EndYear, g.ModelId, g.ImageUrl)).ToList();

        await cacheService.SetAsync(cacheKey, rawDtos, TimeSpan.FromMinutes(30), cancellationToken);
        return rawDtos.Select(g => g with { ImageUrl = urlResolver.Resolve(g.ImageUrl) }).ToList();
    }
}

public sealed record CreateGenerationCommand(
    string Name,
    bool Restyling,
    int StartYear,
    int EndYear,
    Guid ModelId,
    FileUpload Image) : ICommand<GenerationDto>;

public sealed class CreateGenerationCommandValidator : AbstractValidator<CreateGenerationCommand>
{
    public CreateGenerationCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        RuleFor(x => x.StartYear).InclusiveBetween(1900, 2100);
        RuleFor(x => x.EndYear).GreaterThanOrEqualTo(x => x.StartYear).LessThanOrEqualTo(2100);
        RuleFor(x => x.ModelId).NotEmpty();
        RuleFor(x => x.Image)
            .NotNull()
            .Must(f => AllowedImageTypes.IsValid(f, AllowedImageTypes.MaxImageSizeBytes))
            .WithMessage("Image must be JPEG, PNG, or WebP and up to 10 MB.");
    }
}

public sealed class CreateGenerationCommandHandler(
    IModelRepository modelRepository,
    IGenerationRepository generationRepository,
    IFileStorageService fileStorage,
    IFileUrlResolver urlResolver,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<CreateGenerationCommand, GenerationDto>
{
    public async Task<Result<GenerationDto>> Handle(
        CreateGenerationCommand request,
        CancellationToken cancellationToken)
    {
        var model = await modelRepository.GetByIdAsync(request.ModelId, cancellationToken);
        if (model is null)
        {
            return CatalogErrors.ModelNotFound;
        }

        if (await generationRepository.ExistsByNameAsync(request.ModelId, request.Name.Trim(), cancellationToken: cancellationToken))
        {
            return CatalogErrors.GenerationAlreadyExists;
        }

        var uploadResult = await fileStorage.UploadImageAsync(request.Image, "generations", ImageFormat.Jpeg, 75, cancellationToken);
        if (uploadResult.IsFailure)
        {
            return uploadResult.Error;
        }

        var imageUrl = uploadResult.Value;
        try
        {
            var generation = Generation.Create(
                request.Name, request.Restyling, request.StartYear, request.EndYear, request.ModelId, imageUrl);

            await generationRepository.AddAsync(generation, cancellationToken);
            await eventPublisher.PublishAsync(
                new GenerationUpsertedEvent(
                    generation.Id,
                    model.Id,
                    model.BrandId,
                    generation.Name,
                    model.Name,
                    model.Brand?.Name ?? string.Empty,
                    generation.Restyling,
                    generation.StartYear,
                    generation.EndYear,
                    generation.ImageUrl),
                cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await cacheService.RemoveAsync(CatalogCacheKeys.GenerationsAll, cancellationToken);
            await cacheService.RemoveAsync(CatalogCacheKeys.GenerationsByModel(model.Id), cancellationToken);

            return new GenerationDto(
                generation.Id, generation.Name, generation.Restyling, generation.StartYear, generation.EndYear, generation.ModelId, urlResolver.Resolve(generation.ImageUrl));
        }
        catch
        {
            await fileStorage.DeleteAsync(imageUrl, cancellationToken);
            throw;
        }
    }
}

public sealed record UpdateGenerationCommand(
    Guid Id,
    string Name,
    bool Restyling,
    int StartYear,
    int EndYear,
    FileUpload? Image) : ICommand<GenerationDto>;

public sealed class UpdateGenerationCommandValidator : AbstractValidator<UpdateGenerationCommand>
{
    public UpdateGenerationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        RuleFor(x => x.StartYear).InclusiveBetween(1900, 2100);
        RuleFor(x => x.EndYear).GreaterThanOrEqualTo(x => x.StartYear).LessThanOrEqualTo(2100);
        RuleFor(x => x.Image)
            .Must(f => AllowedImageTypes.IsValid(f, AllowedImageTypes.MaxImageSizeBytes))
            .When(x => x.Image is not null)
            .WithMessage("Image must be JPEG, PNG, or WebP and up to 10 MB.");
    }
}

public sealed class UpdateGenerationCommandHandler(
    IGenerationRepository generationRepository,
    IFileStorageService fileStorage,
    IFileUrlResolver urlResolver,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<UpdateGenerationCommand, GenerationDto>
{
    public async Task<Result<GenerationDto>> Handle(
        UpdateGenerationCommand request,
        CancellationToken cancellationToken)
    {
        var generation = await generationRepository.GetByIdAsync(request.Id, cancellationToken);
        if (generation is null)
        {
            return CatalogErrors.GenerationNotFound;
        }

        if (await generationRepository.ExistsByNameAsync(generation.ModelId, request.Name.Trim(), excludeId: generation.Id, cancellationToken))
        {
            return CatalogErrors.GenerationAlreadyExists;
        }

        var oldImageUrl = generation.ImageUrl;
        string? newImageUrl = null;
        if (request.Image is not null)
        {
            var uploadResult = await fileStorage.UploadImageAsync(request.Image, "generations", ImageFormat.Jpeg, 75, cancellationToken);
            if (uploadResult.IsFailure)
            {
                return uploadResult.Error;
            }
            newImageUrl = uploadResult.Value;
        }

        try
        {
            generation.Update(request.Name, request.Restyling, request.StartYear, request.EndYear, newImageUrl);
            await eventPublisher.PublishAsync(
                new GenerationUpsertedEvent(
                    generation.Id,
                    generation.ModelId,
                    generation.Model?.BrandId ?? Guid.Empty,
                    generation.Name,
                    generation.Model?.Name ?? string.Empty,
                    generation.Model?.Brand?.Name ?? string.Empty,
                    generation.Restyling,
                    generation.StartYear,
                    generation.EndYear,
                    generation.ImageUrl),
                cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            if (newImageUrl is not null)
            {
                await fileStorage.DeleteAsync(newImageUrl, cancellationToken);
            }
            throw;
        }

        if (newImageUrl is not null && !string.IsNullOrWhiteSpace(oldImageUrl))
        {
            await fileStorage.DeleteAsync(oldImageUrl, cancellationToken);
        }

        await cacheService.RemoveAsync(CatalogCacheKeys.GenerationsAll, cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.GenerationsByModel(generation.ModelId), cancellationToken);

        return new GenerationDto(
            generation.Id, generation.Name, generation.Restyling, generation.StartYear, generation.EndYear, generation.ModelId, urlResolver.Resolve(generation.ImageUrl));
    }
}

public sealed record DeleteGenerationCommand(Guid Id) : ICommand;

public sealed class DeleteGenerationCommandHandler(
    IGenerationRepository generationRepository,
    IFileStorageService fileStorage,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<DeleteGenerationCommand>
{
    public async Task<Result> Handle(DeleteGenerationCommand request, CancellationToken cancellationToken)
    {
        var generation = await generationRepository.GetByIdAsync(request.Id, cancellationToken);
        if (generation is null)
        {
            return CatalogErrors.GenerationNotFound;
        }

        var imageUrl = generation.ImageUrl;
        generationRepository.Remove(generation);
        await eventPublisher.PublishAsync(new GenerationDeletedEvent(generation.Id), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(imageUrl))
        {
            await fileStorage.DeleteAsync(imageUrl, cancellationToken);
        }

        await cacheService.RemoveAsync(CatalogCacheKeys.GenerationsAll, cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.GenerationsByModel(generation.ModelId), cancellationToken);

        return Result.Success();
    }
}
