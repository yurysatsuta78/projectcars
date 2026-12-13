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

namespace Catalog.Application.Features.Brands;

public sealed record GetAllBrandsQuery : IQuery<IReadOnlyList<BrandDto>>;

public sealed class GetAllBrandsQueryHandler(
    IBrandRepository brandRepository,
    ICacheService cacheService,
    IFileUrlResolver urlResolver)
    : IQueryHandler<GetAllBrandsQuery, IReadOnlyList<BrandDto>>
{
    public async Task<Result<IReadOnlyList<BrandDto>>> Handle(
        GetAllBrandsQuery request,
        CancellationToken cancellationToken)
    {
        var cached = await cacheService.GetAsync<List<BrandDto>>(CatalogCacheKeys.BrandsAll, cancellationToken);
        if (cached is not null)
        {
            return cached.Select(b => b with { ImageUrl = urlResolver.Resolve(b.ImageUrl) }).ToList();
        }

        var brands = await brandRepository.GetAllAsync(cancellationToken);
        var rawDtos = brands.Select(b => new BrandDto(b.Id, b.Name, b.ImageUrl)).ToList();

        await cacheService.SetAsync(CatalogCacheKeys.BrandsAll, rawDtos, TimeSpan.FromMinutes(30), cancellationToken);
        return rawDtos.Select(b => b with { ImageUrl = urlResolver.Resolve(b.ImageUrl) }).ToList();
    }
}

public sealed record CreateBrandCommand(string Name, FileUpload Image) : ICommand<BrandDto>;

public sealed class CreateBrandCommandValidator : AbstractValidator<CreateBrandCommand>
{
    public CreateBrandCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Image)
            .NotNull()
            .Must(f => AllowedImageTypes.IsValid(f, AllowedImageTypes.MaxLogoSizeBytes))
            .WithMessage("Image must be JPEG, PNG, or WebP and up to 5 MB.");
    }
}

public sealed class CreateBrandCommandHandler(
    IBrandRepository brandRepository,
    IFileStorageService fileStorage,
    IFileUrlResolver urlResolver,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<CreateBrandCommand, BrandDto>
{
    public async Task<Result<BrandDto>> Handle(
        CreateBrandCommand request,
        CancellationToken cancellationToken)
    {
        if (await brandRepository.ExistsByNameAsync(request.Name.Trim(), cancellationToken: cancellationToken))
        {
            return CatalogErrors.BrandAlreadyExists;
        }

        var uploadResult = await fileStorage.UploadImageAsync(request.Image, "brands", ImageFormat.Png, cancellationToken: cancellationToken);
        if (uploadResult.IsFailure)
        {
            return uploadResult.Error;
        }

        var imageUrl = uploadResult.Value;
        try
        {
            var brand = Brand.Create(request.Name, imageUrl);
            await brandRepository.AddAsync(brand, cancellationToken);
            await eventPublisher.PublishAsync(new BrandUpsertedEvent(brand.Id, brand.Name, brand.ImageUrl), cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await cacheService.RemoveAsync(CatalogCacheKeys.BrandsAll, cancellationToken);

            return new BrandDto(brand.Id, brand.Name, urlResolver.Resolve(brand.ImageUrl));
        }
        catch
        {
            await fileStorage.DeleteAsync(imageUrl, cancellationToken);
            throw;
        }
    }
}

public sealed record UpdateBrandCommand(Guid Id, string Name, FileUpload? Image) : ICommand<BrandDto>;

public sealed class UpdateBrandCommandValidator : AbstractValidator<UpdateBrandCommand>
{
    public UpdateBrandCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Image)
            .Must(f => AllowedImageTypes.IsValid(f, AllowedImageTypes.MaxLogoSizeBytes))
            .When(x => x.Image is not null)
            .WithMessage("Image must be JPEG, PNG, or WebP and up to 5 MB.");
    }
}

public sealed class UpdateBrandCommandHandler(
    IBrandRepository brandRepository,
    IFileStorageService fileStorage,
    IFileUrlResolver urlResolver,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<UpdateBrandCommand, BrandDto>
{
    public async Task<Result<BrandDto>> Handle(
        UpdateBrandCommand request,
        CancellationToken cancellationToken)
    {
        var brand = await brandRepository.GetByIdAsync(request.Id, cancellationToken);
        if (brand is null)
        {
            return CatalogErrors.BrandNotFound;
        }

        if (await brandRepository.ExistsByNameAsync(request.Name.Trim(), excludeId: brand.Id, cancellationToken))
        {
            return CatalogErrors.BrandAlreadyExists;
        }

        var oldImageUrl = brand.ImageUrl;
        string? newImageUrl = null;

        if (request.Image is not null)
        {
            var uploadResult = await fileStorage.UploadImageAsync(request.Image, "brands", ImageFormat.Png, cancellationToken: cancellationToken);
            if (uploadResult.IsFailure)
            {
                return uploadResult.Error;
            }
            newImageUrl = uploadResult.Value;
        }

        try
        {
            brand.Update(request.Name, newImageUrl);
            await eventPublisher.PublishAsync(new BrandUpsertedEvent(brand.Id, brand.Name, brand.ImageUrl), cancellationToken);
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

        await cacheService.RemoveAsync(CatalogCacheKeys.BrandsAll, cancellationToken);

        return new BrandDto(brand.Id, brand.Name, urlResolver.Resolve(brand.ImageUrl));
    }
}

public sealed record DeleteBrandCommand(Guid Id) : ICommand;

public sealed class DeleteBrandCommandHandler(
    IBrandRepository brandRepository,
    IFileStorageService fileStorage,
    ICacheService cacheService,
    IUnitOfWork unitOfWork,
    ICatalogEventPublisher eventPublisher)
    : ICommandHandler<DeleteBrandCommand>
{
    public async Task<Result> Handle(DeleteBrandCommand request, CancellationToken cancellationToken)
    {
        var brand = await brandRepository.GetByIdWithHierarchyAsync(request.Id, cancellationToken);
        if (brand is null)
        {
            return CatalogErrors.BrandNotFound;
        }

        var modelIds = brand.Models.Select(m => m.Id).ToList();
        var imageUrls = new List<string>();
        if (!string.IsNullOrWhiteSpace(brand.ImageUrl))
        {
            imageUrls.Add(brand.ImageUrl);
        }

        imageUrls.AddRange(brand.Models
            .SelectMany(m => m.Generations)
            .Select(g => g.ImageUrl)
            .Where(url => !string.IsNullOrWhiteSpace(url))!);

        brandRepository.Remove(brand);
        await eventPublisher.PublishAsync(new BrandDeletedEvent(brand.Id), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var imageUrl in imageUrls)
        {
            await fileStorage.DeleteAsync(imageUrl, cancellationToken);
        }

        await cacheService.RemoveAsync(CatalogCacheKeys.BrandsAll, cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.ModelsAll, cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.ModelsByBrand(brand.Id), cancellationToken);
        await cacheService.RemoveAsync(CatalogCacheKeys.GenerationsAll, cancellationToken);
        foreach (var modelId in modelIds)
        {
            await cacheService.RemoveAsync(CatalogCacheKeys.GenerationsByModel(modelId), cancellationToken);
        }

        return Result.Success();
    }
}
