using Auctions.Application.Abstractions;
using Auctions.Domain.Entities;
using Auctions.Domain.Enums;
using Auctions.Domain.Errors;
using Auctions.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using FluentValidation;

namespace Auctions.Application.Features.Admin;

public sealed record ApproveAuctionLotCommand(
    Guid LotId,
    bool StartImmediately,
    DateTime? ScheduledStartsAtUtc,
    bool IsVinVerified,
    string? Comment) : ICommand;

public sealed class ApproveAuctionLotCommandHandler(
    IAuctionLotRepository lotRepository,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<ApproveAuctionLotCommand>
{
    public async Task<Result> Handle(ApproveAuctionLotCommand request, CancellationToken cancellationToken)
    {
        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        var nowUtc = DateTime.UtcNow;
        var result = lot.Approve(
            request.StartImmediately,
            request.ScheduledStartsAtUtc,
            request.IsVinVerified,
            request.Comment,
            nowUtc);

        if (result.IsFailure)
        {
            return result;
        }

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

        return Result.Success();
    }
}

public sealed record RejectAuctionLotCommand(Guid LotId, string Reason) : ICommand;

public sealed class RejectAuctionLotCommandValidator : AbstractValidator<RejectAuctionLotCommand>
{
    public RejectAuctionLotCommandValidator()
    {
        RuleFor(x => x.LotId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}

public sealed class RejectAuctionLotCommandHandler(
    IAuctionLotRepository lotRepository,
    IAuctionEventPublisher eventPublisher,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<RejectAuctionLotCommand>
{
    public async Task<Result> Handle(RejectAuctionLotCommand request, CancellationToken cancellationToken)
    {
        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        var nowUtc = DateTime.UtcNow;
        var result = lot.Reject(request.Reason, nowUtc);
        if (result.IsFailure)
        {
            return result;
        }

        await eventPublisher.PublishAsync(
            new ReleaseDepositRequestedEvent(
                lot.Id,
                lot.SellerId,
                DepositRole.Seller,
                $"Заявка отклонена модератором: {request.Reason}",
                $"moderation-reject:{lot.Id}",
                nowUtc),
            cancellationToken);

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

        return Result.Success();
    }
}

public sealed record ResolveDisputeCommand(
    Guid LotId,
    Guid AdminUserId,
    DisputeResolution Resolution,
    string Comment,
    int? BanDays) : ICommand;

public sealed class ResolveDisputeCommandValidator : AbstractValidator<ResolveDisputeCommand>
{
    public ResolveDisputeCommandValidator()
    {
        RuleFor(x => x.LotId).NotEmpty();
        RuleFor(x => x.AdminUserId).NotEmpty();
        RuleFor(x => x.Comment).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.BanDays).InclusiveBetween(0, 365).When(x => x.BanDays.HasValue);
    }
}

public sealed class ResolveDisputeCommandHandler(
    IAuctionLotRepository lotRepository,
    IBidderLotDepositRepository depositRepository,
    IAuctionReferenceRepository referenceRepository,
    IAuctionEventPublisher eventPublisher,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<ResolveDisputeCommand>
{
    public async Task<Result> Handle(ResolveDisputeCommand request, CancellationToken cancellationToken)
    {
        var lot = await lotRepository.GetByIdWithDetailsAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        var nowUtc = DateTime.UtcNow;
        var resolveResult = lot.ResolveOpenDispute(
            request.AdminUserId,
            request.Resolution,
            request.Comment,
            request.BanDays,
            nowUtc);

        if (resolveResult.IsFailure)
        {
            return resolveResult.Error;
        }

        var dispute = resolveResult.Value;
        await depositRepository.DeactivateByLotAsync(lot.Id, cancellationToken);

        if (request.Resolution == DisputeResolution.MutualCancel)
        {
            await eventPublisher.PublishAsync(
                new ReleaseDepositRequestedEvent(
                    lot.Id,
                    lot.SellerId,
                    DepositRole.Seller,
                    $"Спор закрыт по обоюдному согласию: {request.Comment}",
                    $"dispute-mutual-seller:{lot.Id}",
                    nowUtc),
                cancellationToken);

            if (lot.CurrentWinnerId.HasValue)
            {
                await eventPublisher.PublishAsync(
                    new ReleaseDepositRequestedEvent(
                        lot.Id,
                        lot.CurrentWinnerId.Value,
                        DepositRole.Buyer,
                        $"Спор закрыт по обоюдному согласию: {request.Comment}",
                        $"dispute-mutual-buyer:{lot.Id}:{lot.CurrentWinnerId.Value}",
                        nowUtc),
                    cancellationToken);
            }
        }
        else
        {
            var sellerAtFault = request.Resolution == DisputeResolution.BuyerWins;
            var offenderId = sellerAtFault ? lot.SellerId : lot.CurrentWinnerId!.Value;
            var offenderRole = sellerAtFault ? DepositRole.Seller : DepositRole.Buyer;
            var winnerOfDisputeId = sellerAtFault ? lot.CurrentWinnerId : lot.SellerId;
            var winnerOfDisputeRole = sellerAtFault ? DepositRole.Buyer : DepositRole.Seller;

            var banDays = dispute.BanDays ?? AuctionLot.DefaultBanDays;
            DateTime? banUntilUtc = banDays > 0 ? nowUtc.AddDays(banDays) : null;

            if (banUntilUtc.HasValue)
            {
                var offender = await referenceRepository.GetUserAsync(offenderId, cancellationToken);
                if (offender is not null)
                {
                    offender.SetAuctionBan(banUntilUtc, request.Comment);
                }

                await eventPublisher.PublishAsync(
                    new UserAuctionBanChangedEvent(offenderId, banUntilUtc, request.Comment, nowUtc),
                    cancellationToken);
            }

            await eventPublisher.PublishAsync(
                new CaptureDepositRequestedEvent(
                    lot.Id,
                    offenderId,
                    offenderRole,
                    $"Решение по спору: {request.Comment}",
                    $"dispute-capture:{lot.Id}:{offenderId}",
                    nowUtc),
                cancellationToken);

            if (winnerOfDisputeId.HasValue)
            {
                await eventPublisher.PublishAsync(
                    new ReleaseDepositRequestedEvent(
                        lot.Id,
                        winnerOfDisputeId.Value,
                        winnerOfDisputeRole,
                        $"Возврат задатка по итогам спора: {request.Comment}",
                        $"dispute-release:{lot.Id}:{winnerOfDisputeId.Value}",
                        nowUtc),
                    cancellationToken);
            }
        }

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

        return Result.Success();
    }
}
