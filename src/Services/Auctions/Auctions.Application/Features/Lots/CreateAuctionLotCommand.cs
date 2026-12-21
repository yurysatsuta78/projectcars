using Auctions.Application.Abstractions;
using Auctions.Domain.Entities;
using Auctions.Domain.Errors;
using Auctions.Domain.Repositories;
using Auctions.Domain.ValueObjects;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using FluentValidation;

namespace Auctions.Application.Features.Lots;

public sealed record CreateAuctionLotCommand(
    Guid SellerId,
    Guid GenerationId,
    Guid CityId,
    int ProdYear,
    int Mileage,
    double EngineVolume,
    int EnginePower,
    string EngineType,
    string TransmissionType,
    string DriveTrain,
    string BodyType,
    string Color,
    string InteriorColor,
    string InteriorMaterial,
    string CarState,
    string RegistrationCountry,
    string Description,
    string? Vin,
    decimal StartPrice,
    decimal BidStep,
    decimal? ReservePrice,
    int DurationHours,
    DateTime? RequestedStartsAtUtc,
    IReadOnlyList<FileUpload> Images,
    FileUpload? VinPlateImage,
    AuctionCarOptions? Options = null) : ICommand<Guid>;

public sealed class CreateAuctionLotCommandValidator : AbstractValidator<CreateAuctionLotCommand>
{
    public CreateAuctionLotCommandValidator()
    {
        RuleFor(x => x.SellerId).NotEmpty();
        RuleFor(x => x.GenerationId).NotEmpty();
        RuleFor(x => x.CityId).NotEmpty();
        RuleFor(x => x.ProdYear).InclusiveBetween(1900, DateTime.UtcNow.Year + 1);
        RuleFor(x => x.Mileage).GreaterThanOrEqualTo(0);
        RuleFor(x => x.EngineVolume).InclusiveBetween(0.0, 20.0);
        RuleFor(x => x.EnginePower).InclusiveBetween(1, 3000);
        RuleFor(x => x.EngineType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.TransmissionType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.DriveTrain).NotEmpty().MaximumLength(100);
        RuleFor(x => x.BodyType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Color).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(5000);
        RuleFor(x => x.Vin)
            .Must(VinValidator.IsValid)
            .WithMessage("VIN должен состоять из 17 латинских символов и цифр (без I, O, Q).");
        RuleFor(x => x.StartPrice).GreaterThan(0m);
        RuleFor(x => x.BidStep).GreaterThan(0m);
        RuleFor(x => x.ReservePrice)
            .GreaterThanOrEqualTo(x => x.StartPrice)
            .When(x => x.ReservePrice.HasValue)
            .WithMessage("Резервная цена не может быть меньше стартовой.");
        RuleFor(x => x.DurationHours).InclusiveBetween(1, 24 * 14);
        RuleFor(x => x.Images)
            .NotEmpty().WithMessage("Необходимо загрузить хотя бы одно фото автомобиля.")
            .Must(imgs => imgs.Count <= 20).WithMessage("Максимум 20 фотографий на лот.");
    }
}

public sealed class CreateAuctionLotCommandHandler(
    IAuctionLotRepository lotRepository,
    IAuctionReferenceRepository referenceRepository,
    IFileStorageService fileStorage,
    IAuctionEventPublisher eventPublisher,
    IUnitOfWork unitOfWork) : ICommandHandler<CreateAuctionLotCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateAuctionLotCommand request, CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        var seller = await referenceRepository.GetUserAsync(request.SellerId, cancellationToken);
        if (seller is null)
        {
            seller = new UserReplica(request.SellerId, "Участник", string.Empty, string.Empty);
            await referenceRepository.UpsertUserAsync(seller, cancellationToken);
        }
        else if (seller.IsAuctionBanned(nowUtc))
        {
            return AuctionErrors.UserAuctionBanned(seller.AuctionBannedUntilUtc!.Value);
        }

        var generation = await referenceRepository.GetGenerationAsync(request.GenerationId, cancellationToken);
        if (generation is null || generation.IsDeleted)
        {
            return AuctionErrors.ReferenceNotFound("Поколение автомобиля", request.GenerationId);
        }

        var city = await referenceRepository.GetCityAsync(request.CityId, cancellationToken);
        if (city is null || city.IsDeleted)
        {
            return AuctionErrors.ReferenceNotFound("Город", request.CityId);
        }

        foreach (var img in request.Images)
        {
            if (!AllowedImageTypes.IsValid(img))
            {
                return Error.Validation("Auctions.InvalidImage", $"Файл '{img.FileName}' имеет неподдерживаемый формат или размер > 10 МБ.");
            }
        }

        if (request.VinPlateImage is not null && !AllowedImageTypes.IsValid(request.VinPlateImage))
        {
            return Error.Validation("Auctions.InvalidVinPlateImage", "Фото таблички VIN имеет неподдерживаемый формат или размер > 10 МБ.");
        }

        var uploadedKeys = new List<string>();
        string? vinPlateKey = null;

        try
        {
            foreach (var img in request.Images)
            {
                var upload = await fileStorage.UploadImageAsync(img, "auctions", ImageFormat.Jpeg, 80, cancellationToken);
                if (upload.IsFailure)
                {
                    await CleanupUploadedFilesAsync(uploadedKeys, vinPlateKey, cancellationToken);
                    return upload.Error;
                }

                uploadedKeys.Add(upload.Value);
            }

            if (request.VinPlateImage is not null)
            {
                var vinUpload = await fileStorage.UploadImageAsync(
                    request.VinPlateImage,
                    "auctions-vin-private",
                    ImageFormat.Jpeg,
                    85,
                    cancellationToken);

                if (vinUpload.IsFailure)
                {
                    await CleanupUploadedFilesAsync(uploadedKeys, vinPlateKey, cancellationToken);
                    return vinUpload.Error;
                }

                vinPlateKey = vinUpload.Value;
            }

            var lotResult = AuctionLot.Create(
                sellerId: request.SellerId,
                generationId: request.GenerationId,
                cityId: request.CityId,
                prodYear: request.ProdYear,
                mileage: request.Mileage,
                engineVolume: request.EngineVolume,
                enginePower: request.EnginePower,
                engineType: request.EngineType,
                transmissionType: request.TransmissionType,
                driveTrain: request.DriveTrain,
                bodyType: request.BodyType,
                color: request.Color,
                interiorColor: request.InteriorColor,
                interiorMaterial: request.InteriorMaterial,
                carState: request.CarState,
                registrationCountry: request.RegistrationCountry,
                description: request.Description,
                vin: request.Vin,
                vinPlateImageUrl: vinPlateKey,
                startPrice: request.StartPrice,
                bidStep: request.BidStep,
                reservePrice: request.ReservePrice,
                durationHours: request.DurationHours,
                requestedStartsAtUtc: request.RequestedStartsAtUtc,
                nowUtc: nowUtc,
                options: request.Options);

            if (lotResult.IsFailure)
            {
                await CleanupUploadedFilesAsync(uploadedKeys, vinPlateKey, cancellationToken);
                return lotResult.Error;
            }

            var lot = lotResult.Value;
            for (var i = 0; i < uploadedKeys.Count; i++)
            {
                lot.AddImage(uploadedKeys[i], isMain: i == 0);
            }

            await lotRepository.AddAsync(lot, cancellationToken);

            await eventPublisher.PublishAsync(
                new FreezeDepositRequestedEvent(
                    CorrelationId: Guid.NewGuid(),
                    LotId: lot.Id,
                    BidId: null,
                    UserId: request.SellerId,
                    Role: DepositRole.Seller,
                    Amount: AuctionLot.FixedDepositAmount,
                    IdempotencyKey: $"seller-deposit:{lot.Id}:{request.SellerId}",
                    RequestedAtUtc: nowUtc),
                cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return lot.Id;
        }
        catch
        {
            await CleanupUploadedFilesAsync(uploadedKeys, vinPlateKey, cancellationToken);
            throw;
        }
    }

    private async Task CleanupUploadedFilesAsync(
        IEnumerable<string> keys,
        string? vinPlateKey,
        CancellationToken cancellationToken)
    {
        foreach (var key in keys)
        {
            try { await fileStorage.DeleteAsync(key, cancellationToken); } catch { /* best-effort */ }
        }

        if (!string.IsNullOrWhiteSpace(vinPlateKey))
        {
            try { await fileStorage.DeleteAsync(vinPlateKey, cancellationToken); } catch { /* best-effort */ }
        }
    }
}
