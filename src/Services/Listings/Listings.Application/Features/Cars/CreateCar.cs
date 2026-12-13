using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Domain;
using FluentValidation;
using Listings.Application.DTOs;
using Listings.Domain.Entities;
using Listings.Domain.Enums;
using Listings.Domain.Errors;
using Listings.Domain.Repositories;
using Listings.Domain.ValueObjects;

namespace Listings.Application.Features.Cars;

public sealed record CreateCarCommand(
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
    Guid GenerationId,
    Guid CityId,
    Guid SellerId,
    string SellerName,
    string SellerSurname,
    string SellerPhone,
    IReadOnlyList<FileUpload> Images) : ICommand<CarDto>;

public sealed class CreateCarCommandValidator : AbstractValidator<CreateCarCommand>
{
    public CreateCarCommandValidator()
    {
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
        RuleFor(x => x.GenerationId).NotEmpty();
        RuleFor(x => x.CityId).NotEmpty();
        RuleFor(x => x.SellerId).NotEmpty();
        RuleFor(x => x.Images)
            .NotNull()
            .Must(i => i.Count is >= 1 and <= 10)
            .WithMessage("Provide between 1 and 10 images.");
        RuleForEach(x => x.Images)
            .Must(f => AllowedImageTypes.IsValid(f, AllowedImageTypes.MaxImageSizeBytes))
            .WithMessage("Each image must be JPEG, PNG, or WebP and up to 10 MB.");
    }
}

public sealed class CreateCarCommandHandler(
    ICarRepository carRepository,
    IReferenceReplicaRepository referenceRepository,
    IFileStorageService fileStorage,
    IFileUrlResolver urlResolver,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateCarCommand, CarDto>
{
    public async Task<Result<CarDto>> Handle(CreateCarCommand request, CancellationToken cancellationToken)
    {
        var generation = await referenceRepository.GetGenerationAsync(request.GenerationId, cancellationToken);
        if (generation is null)
        {
            return ListingsErrors.GenerationNotFound;
        }

        if (request.ProdYear < generation.StartYear || request.ProdYear > generation.EndYear)
        {
            return ListingsErrors.ProdYearOutOfRange;
        }

        var city = await referenceRepository.GetCityAsync(request.CityId, cancellationToken);
        if (city is null)
        {
            return ListingsErrors.CityNotFound;
        }

        var uploadedUrls = new List<string>(request.Images.Count);
        try
        {
            foreach (var file in request.Images)
            {
                var uploadResult = await fileStorage.UploadImageAsync(file, "cars", ImageFormat.Jpeg, 75, cancellationToken);
                if (uploadResult.IsFailure)
                {
                    foreach (var url in uploadedUrls)
                    {
                        await fileStorage.DeleteAsync(url, cancellationToken);
                    }

                    return uploadResult.Error;
                }

                uploadedUrls.Add(uploadResult.Value);
            }

            var car = Car.Create(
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
                request.GenerationId,
                request.CityId,
                request.SellerId);

            foreach (var url in uploadedUrls)
            {
                car.AddImage(url);
            }

            await referenceRepository.EnsureSellerExistsAsync(
                request.SellerId,
                request.SellerName,
                request.SellerSurname,
                request.SellerPhone,
                cancellationToken);

            await carRepository.AddAsync(car, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            var created = await carRepository.GetByIdAsync(car.Id, includeDetails: true, cancellationToken);
            return CarMapper.ToDto(created ?? car, urlResolver);
        }
        catch
        {
            foreach (var url in uploadedUrls)
            {
                await fileStorage.DeleteAsync(url, cancellationToken);
            }

            throw;
        }
    }
}
