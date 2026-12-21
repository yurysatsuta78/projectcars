using Auctions.Application.Abstractions;
using Auctions.Domain.Enums;
using Auctions.Domain.Errors;
using Auctions.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Domain;
using FluentValidation;

namespace Auctions.Application.Features.PostAuction;

public sealed record OpenDisputeCommand(
    Guid LotId,
    Guid ActorUserId,
    string Reason,
    IReadOnlyList<FileUpload> EvidenceImages) : ICommand<Guid>;

public sealed class OpenDisputeCommandValidator : AbstractValidator<OpenDisputeCommand>
{
    public OpenDisputeCommandValidator()
    {
        RuleFor(x => x.LotId).NotEmpty();
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(10).MaximumLength(2000);
        RuleFor(x => x.EvidenceImages)
            .Must(files => files.Count <= 5)
            .WithMessage("Можно прикрепить не более 5 фото/скриншотов доказательств.");
    }
}

public sealed class OpenDisputeCommandHandler(
    IAuctionLotRepository lotRepository,
    IFileStorageService fileStorage,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<OpenDisputeCommand, Guid>
{
    public async Task<Result<Guid>> Handle(OpenDisputeCommand request, CancellationToken cancellationToken)
    {
        var lot = await lotRepository.GetByIdWithDetailsAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        foreach (var img in request.EvidenceImages)
        {
            if (!AllowedImageTypes.IsValid(img))
            {
                return Error.Validation("Auctions.InvalidEvidenceImage", $"Файл '{img.FileName}' имеет неподдерживаемый формат или размер > 10 МБ.");
            }
        }

        var uploadedKeys = new List<string>();
        foreach (var img in request.EvidenceImages)
        {
            var upload = await fileStorage.UploadImageAsync(img, "auctions-disputes", ImageFormat.Jpeg, 85, cancellationToken);
            if (upload.IsFailure)
            {
                foreach (var key in uploadedKeys)
                {
                    try { await fileStorage.DeleteAsync(key, cancellationToken); } catch { /* best-effort */ }
                }
                return upload.Error;
            }
            uploadedKeys.Add(upload.Value);
        }

        var nowUtc = DateTime.UtcNow;
        var disputeResult = lot.OpenDispute(request.ActorUserId, request.Reason, uploadedKeys, nowUtc);
        if (disputeResult.IsFailure)
        {
            foreach (var key in uploadedKeys)
            {
                try { await fileStorage.DeleteAsync(key, cancellationToken); } catch { /* best-effort */ }
            }
            return disputeResult.Error;
        }

        await lotRepository.AddDisputeAsync(disputeResult.Value, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await realtimeNotifier.NotifyLotStatusChangedAsync(
            new LotStatusChangedNotification(
                lot.Id,
                lot.Status.ToString(),
                lot.CurrentPrice,
                lot.BidCount,
                lot.CurrentWinnerId,
                lot.EndsAtUtc,
                nowUtc),
            cancellationToken);

        return disputeResult.Value.Id;
    }
}

public sealed record RespondToDisputeCommand(
    Guid LotId,
    Guid ActorUserId,
    string Response,
    IReadOnlyList<FileUpload> EvidenceImages) : ICommand;

public sealed class RespondToDisputeCommandValidator : AbstractValidator<RespondToDisputeCommand>
{
    public RespondToDisputeCommandValidator()
    {
        RuleFor(x => x.LotId).NotEmpty();
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.Response).NotEmpty().MinimumLength(5).MaximumLength(2000);
        RuleFor(x => x.EvidenceImages)
            .Must(files => files.Count <= 5)
            .WithMessage("Можно прикрепить не более 5 фото/скриншотов доказательств.");
    }
}

public sealed class RespondToDisputeCommandHandler(
    IAuctionLotRepository lotRepository,
    IFileStorageService fileStorage,
    IUnitOfWork unitOfWork) : ICommandHandler<RespondToDisputeCommand>
{
    public async Task<Result> Handle(RespondToDisputeCommand request, CancellationToken cancellationToken)
    {
        var lot = await lotRepository.GetByIdWithDetailsAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        var isParticipant = request.ActorUserId == lot.SellerId ||
                            (lot.CurrentWinnerId.HasValue && request.ActorUserId == lot.CurrentWinnerId.Value);
        if (!isParticipant)
        {
            return AuctionErrors.NotLotParticipant();
        }

        var dispute = lot.Disputes.FirstOrDefault(d => d.Status == DisputeStatus.Open);
        if (dispute is null)
        {
            return AuctionErrors.DisputeNotFound();
        }

        if (dispute.OpenedByUserId == request.ActorUserId)
        {
            return Error.Validation("Auctions.DisputeSelfResponse", "Ответ на спор подаётся второй стороной сделки.");
        }

        var uploadedKeys = new List<string>();
        foreach (var img in request.EvidenceImages)
        {
            if (!AllowedImageTypes.IsValid(img))
            {
                return Error.Validation("Auctions.InvalidEvidenceImage", $"Файл '{img.FileName}' имеет неподдерживаемый формат или размер > 10 МБ.");
            }

            var upload = await fileStorage.UploadImageAsync(img, "auctions-disputes", ImageFormat.Jpeg, 85, cancellationToken);
            if (upload.IsFailure)
            {
                foreach (var key in uploadedKeys)
                {
                    try { await fileStorage.DeleteAsync(key, cancellationToken); } catch { /* best-effort */ }
                }
                return upload.Error;
            }
            uploadedKeys.Add(upload.Value);
        }

        var result = dispute.AddCounterpartyResponse(request.Response, uploadedKeys, DateTime.UtcNow);
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
