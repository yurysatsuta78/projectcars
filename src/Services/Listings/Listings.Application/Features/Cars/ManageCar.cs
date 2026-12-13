using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Domain;
using FluentValidation;
using Listings.Application.DTOs;
using Listings.Domain.Enums;
using Listings.Domain.Errors;
using Listings.Domain.Repositories;
using Listings.Domain.ValueObjects;

namespace Listings.Application.Features.Cars;

public sealed record UpdateCarCommand(
    Guid Id,
    Guid ActorUserId,
    bool IsAdmin,
    decimal Price,
    double EngineVolume,
    string TransmissionType,
    string BodyType,
    string EngineType,
    string DriveTrain,
    int EnginePower,
    int Mileage,
    int ProdYear,
    string Color,
    string InteriorColor,
    string InteriorMaterial,
    string Description,
    string CarState,
    string RegistrationCountry,
    CarOptions Options,
    Guid CityId) : ICommand<CarDto>;

public sealed class UpdateCarCommandValidator : AbstractValidator<UpdateCarCommand>
{
    public UpdateCarCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Price).GreaterThan(0);
        RuleFor(x => x.EngineVolume).GreaterThanOrEqualTo(0).LessThan(30.0);
        RuleFor(x => x.TransmissionType)
            .NotEmpty()
            .Must(v => CarAllowedValues.TransmissionTypes.Contains(v))
            .WithMessage("Invalid transmission type.");
        RuleFor(x => x.BodyType)
            .NotEmpty()
            .Must(v => CarAllowedValues.BodyTypes.Contains(v))
            .WithMessage("Invalid body type.");
        RuleFor(x => x.EngineType)
            .NotEmpty()
            .Must(v => CarAllowedValues.EngineTypes.Contains(v))
            .WithMessage("Invalid engine type.");
        RuleFor(x => x.DriveTrain)
            .NotEmpty()
            .Must(v => CarAllowedValues.DriveTrains.Contains(v))
            .WithMessage("Invalid drivetrain.");
        RuleFor(x => x.EnginePower).GreaterThan(0).LessThanOrEqualTo(5000);
        RuleFor(x => x.Mileage).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ProdYear).InclusiveBetween(1900, DateTime.UtcNow.Year + 1);
        RuleFor(x => x.Color).NotEmpty().MaximumLength(30);
        RuleFor(x => x.InteriorColor).NotEmpty().MaximumLength(30);
        RuleFor(x => x.InteriorMaterial).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.CarState).NotEmpty().MaximumLength(30);
        RuleFor(x => x.RegistrationCountry).NotEmpty().MaximumLength(50);
        RuleFor(x => x.CityId).NotEmpty();
    }
}

public sealed class UpdateCarCommandHandler(
    ICarRepository carRepository,
    IReferenceReplicaRepository referenceRepository,
    IFileUrlResolver urlResolver,
    IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateCarCommand, CarDto>
{
    public async Task<Result<CarDto>> Handle(UpdateCarCommand request, CancellationToken cancellationToken)
    {
        var car = await carRepository.GetByIdAsync(request.Id, includeDetails: true, cancellationToken);
        if (car is null)
        {
            return ListingsErrors.CarNotFound;
        }

        if (car.SellerId != request.ActorUserId && !request.IsAdmin)
        {
            return ListingsErrors.Forbidden;
        }

        var generation = await referenceRepository.GetGenerationAsync(car.GenerationId, cancellationToken);
        if (generation is not null && (request.ProdYear < generation.StartYear || request.ProdYear > generation.EndYear))
        {
            return ListingsErrors.ProdYearOutOfRange;
        }

        var city = await referenceRepository.GetCityAsync(request.CityId, cancellationToken);
        if (city is null)
        {
            return ListingsErrors.CityNotFound;
        }

        car.Update(
            request.Price,
            request.EngineVolume,
            request.TransmissionType,
            request.BodyType,
            request.EngineType,
            request.DriveTrain,
            request.EnginePower,
            request.Mileage,
            request.ProdYear,
            request.Color,
            request.InteriorColor,
            request.InteriorMaterial,
            request.Description,
            request.CarState,
            request.RegistrationCountry,
            request.Options,
            request.CityId);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var refreshed = await carRepository.GetByIdReadOnlyAsync(car.Id, cancellationToken);
        return CarMapper.ToDto(refreshed ?? car, urlResolver);
    }
}

public sealed record ChangeCarStatusCommand(Guid Id, Guid ActorUserId, bool IsAdmin, CarStatus TargetStatus) : ICommand;

public sealed class ChangeCarStatusCommandHandler(
    ICarRepository carRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ChangeCarStatusCommand>
{
    public async Task<Result> Handle(ChangeCarStatusCommand request, CancellationToken cancellationToken)
    {
        var car = await carRepository.GetByIdAsync(request.Id, includeDetails: false, cancellationToken);
        if (car is null)
        {
            return ListingsErrors.CarNotFound;
        }

        if (car.SellerId != request.ActorUserId && !request.IsAdmin)
        {
            return ListingsErrors.Forbidden;
        }

        var result = request.TargetStatus switch
        {
            CarStatus.Hidden => car.Hide(),
            CarStatus.Active => car.Unhide(),
            CarStatus.Sold => car.MarkAsSold(),
            _ => Error.Validation("Car.InvalidStatus", "Invalid target status.")
        };

        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

public sealed record DeleteCarCommand(Guid Id, Guid ActorUserId, bool IsAdmin) : ICommand;

public sealed class DeleteCarCommandHandler(
    ICarRepository carRepository,
    IFileStorageService fileStorage,
    IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteCarCommand>
{
    public async Task<Result> Handle(DeleteCarCommand request, CancellationToken cancellationToken)
    {
        var car = await carRepository.GetByIdAsync(request.Id, includeDetails: true, cancellationToken);
        if (car is null)
        {
            return ListingsErrors.CarNotFound;
        }

        if (car.SellerId != request.ActorUserId && !request.IsAdmin)
        {
            return ListingsErrors.Forbidden;
        }

        var imageUrls = car.Images.Select(i => i.ImageUrl).ToList();
        carRepository.Remove(car);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var url in imageUrls)
        {
            await fileStorage.DeleteAsync(url, cancellationToken);
        }

        return Result.Success();
    }
}

public sealed record AddCarImagesCommand(
    Guid CarId,
    Guid ActorUserId,
    bool IsAdmin,
    IReadOnlyList<FileUpload> Images) : ICommand<IReadOnlyList<CarImageDto>>;

public sealed class AddCarImagesCommandValidator : AbstractValidator<AddCarImagesCommand>
{
    public AddCarImagesCommandValidator()
    {
        RuleFor(x => x.CarId).NotEmpty();
        RuleFor(x => x.Images)
            .NotNull()
            .Must(i => i.Count is >= 1 and <= 10)
            .WithMessage("Provide between 1 and 10 images.");
        RuleForEach(x => x.Images)
            .Must(f => AllowedImageTypes.IsValid(f, AllowedImageTypes.MaxImageSizeBytes))
            .WithMessage("Each image must be JPEG, PNG, or WebP and up to 10 MB.");
    }
}

public sealed class AddCarImagesCommandHandler(
    ICarRepository carRepository,
    IFileStorageService fileStorage,
    IFileUrlResolver urlResolver)
    : ICommandHandler<AddCarImagesCommand, IReadOnlyList<CarImageDto>>
{
    public async Task<Result<IReadOnlyList<CarImageDto>>> Handle(
        AddCarImagesCommand request,
        CancellationToken cancellationToken)
    {
        var car = await carRepository.GetByIdReadOnlyAsync(request.CarId, cancellationToken);
        if (car is null)
        {
            return ListingsErrors.CarNotFound;
        }

        if (car.SellerId != request.ActorUserId && !request.IsAdmin)
        {
            return ListingsErrors.Forbidden;
        }

        if (car.Images.Count + request.Images.Count > 10)
        {
            return ListingsErrors.TooManyImages;
        }

        var uploadedUrls = new List<string>(request.Images.Count);
        try
        {
            foreach (var file in request.Images)
            {
                var uploadResult = await fileStorage.UploadImageAsync(file, "cars", ImageFormat.Jpeg, 75, cancellationToken);
                if (uploadResult.IsFailure)
                {
                    await CleanupUploadedAsync(uploadedUrls, cancellationToken);
                    return uploadResult.Error;
                }

                uploadedUrls.Add(uploadResult.Value);
            }

            var lockResult = await carRepository.ExecuteWithCarLockAsync<Result<IReadOnlyList<CarImageDto>>>(
                request.CarId,
                (lockedCar, _) =>
                {
                    if (lockedCar is null)
                    {
                        return Task.FromResult<Result<IReadOnlyList<CarImageDto>>>(ListingsErrors.CarNotFound);
                    }

                    if (lockedCar.SellerId != request.ActorUserId && !request.IsAdmin)
                    {
                        return Task.FromResult<Result<IReadOnlyList<CarImageDto>>>(ListingsErrors.Forbidden);
                    }

                    if (lockedCar.Images.Count + uploadedUrls.Count > 10)
                    {
                        return Task.FromResult<Result<IReadOnlyList<CarImageDto>>>(ListingsErrors.TooManyImages);
                    }

                    foreach (var url in uploadedUrls)
                    {
                        lockedCar.AddImage(url);
                    }

                    IReadOnlyList<CarImageDto> dtos = lockedCar.Images
                        .OrderBy(i => i.SortOrder)
                        .Select(i => new CarImageDto(i.Id, urlResolver.Resolve(i.ImageUrl) ?? i.ImageUrl, i.SortOrder, i.IsMain))
                        .ToArray();

                    return Task.FromResult(Result.Success(dtos));
                },
                cancellationToken);

            if (lockResult.IsFailure)
            {
                await CleanupUploadedAsync(uploadedUrls, cancellationToken);
            }

            return lockResult;
        }
        catch
        {
            await CleanupUploadedAsync(uploadedUrls, cancellationToken);
            throw;
        }
    }

    private async Task CleanupUploadedAsync(IReadOnlyList<string> urls, CancellationToken cancellationToken)
    {
        foreach (var url in urls)
        {
            await fileStorage.DeleteAsync(url, cancellationToken);
        }
    }
}

public sealed record RemoveCarImageCommand(Guid CarId, Guid ImageId, Guid ActorUserId, bool IsAdmin) : ICommand;

public sealed class RemoveCarImageCommandHandler(
    ICarRepository carRepository,
    IFileStorageService fileStorage)
    : ICommandHandler<RemoveCarImageCommand>
{
    public async Task<Result> Handle(RemoveCarImageCommand request, CancellationToken cancellationToken)
    {
        var outcome = await carRepository.ExecuteWithCarLockAsync<Result<string>>(
            request.CarId,
            (car, _) =>
            {
                if (car is null)
                {
                    return Task.FromResult<Result<string>>(ListingsErrors.CarNotFound);
                }

                if (car.SellerId != request.ActorUserId && !request.IsAdmin)
                {
                    return Task.FromResult<Result<string>>(ListingsErrors.Forbidden);
                }

                var removed = car.RemoveImage(request.ImageId);
                if (removed is null)
                {
                    return Task.FromResult<Result<string>>(ListingsErrors.ImageNotFound);
                }

                return Task.FromResult(Result.Success(removed.ImageUrl));
            },
            cancellationToken);

        if (outcome.IsFailure)
        {
            return outcome.Error;
        }

        await fileStorage.DeleteAsync(outcome.Value, cancellationToken);
        return Result.Success();
    }
}

public sealed record SetMainCarImageCommand(Guid CarId, Guid ImageId, Guid ActorUserId, bool IsAdmin) : ICommand;

public sealed class SetMainCarImageCommandHandler(
    ICarRepository carRepository)
    : ICommandHandler<SetMainCarImageCommand>
{
    public async Task<Result> Handle(SetMainCarImageCommand request, CancellationToken cancellationToken)
    {
        return await carRepository.ExecuteWithCarLockAsync<Result>(
            request.CarId,
            (car, _) =>
            {
                if (car is null)
                {
                    return Task.FromResult(Result.Failure(ListingsErrors.CarNotFound));
                }

                if (car.SellerId != request.ActorUserId && !request.IsAdmin)
                {
                    return Task.FromResult(Result.Failure(ListingsErrors.Forbidden));
                }

                return Task.FromResult(car.SetMainImage(request.ImageId));
            },
            cancellationToken);
    }
}
