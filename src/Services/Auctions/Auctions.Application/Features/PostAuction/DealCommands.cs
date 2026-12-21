using Auctions.Application.Abstractions;
using Auctions.Domain.Entities;
using Auctions.Domain.Enums;
using Auctions.Domain.Errors;
using Auctions.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using FluentValidation;

namespace Auctions.Application.Features.PostAuction;

public sealed record ConfirmDealByCodeCommand(Guid LotId, Guid SellerId, string Code) : ICommand;

public sealed class ConfirmDealByCodeCommandValidator : AbstractValidator<ConfirmDealByCodeCommand>
{
    public ConfirmDealByCodeCommandValidator()
    {
        RuleFor(x => x.LotId).NotEmpty();
        RuleFor(x => x.SellerId).NotEmpty();
        RuleFor(x => x.Code)
            .NotEmpty()
            .Length(6)
            .Matches("^[0-9]{6}$").WithMessage("Код подтверждения должен состоять из 6 цифр.");
    }
}

public sealed class ConfirmDealByCodeCommandHandler(
    IAuctionLotRepository lotRepository,
    IBidderLotDepositRepository depositRepository,
    IAuctionEventPublisher eventPublisher,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<ConfirmDealByCodeCommand>
{
    public async Task<Result> Handle(ConfirmDealByCodeCommand request, CancellationToken cancellationToken)
    {
        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        var nowUtc = DateTime.UtcNow;
        var result = lot.ConfirmDealByCode(request.SellerId, request.Code, nowUtc);
        if (result.IsFailure)
        {
            return result;
        }

        await ReleaseBothDepositsOnCompletionAsync(lot, depositRepository, eventPublisher, nowUtc, cancellationToken);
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

    internal static async Task ReleaseBothDepositsOnCompletionAsync(
        AuctionLot lot,
        IBidderLotDepositRepository depositRepository,
        IAuctionEventPublisher eventPublisher,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        await depositRepository.DeactivateByLotAsync(lot.Id, cancellationToken);

        await eventPublisher.PublishAsync(
            new ReleaseDepositRequestedEvent(
                lot.Id,
                lot.SellerId,
                DepositRole.Seller,
                "Сделка успешно завершена — возврат задатка продавца",
                $"deal-complete-seller:{lot.Id}",
                nowUtc),
            cancellationToken);

        if (lot.CurrentWinnerId.HasValue)
        {
            await eventPublisher.PublishAsync(
                new ReleaseDepositRequestedEvent(
                    lot.Id,
                    lot.CurrentWinnerId.Value,
                    DepositRole.Buyer,
                    "Сделка успешно завершена — возврат задатка победителя",
                    $"deal-complete-buyer:{lot.Id}:{lot.CurrentWinnerId.Value}",
                    nowUtc),
                cancellationToken);
        }
    }
}

public sealed record ConfirmDealCommand(Guid LotId, Guid ActorUserId) : ICommand;

public sealed class ConfirmDealCommandHandler(
    IAuctionLotRepository lotRepository,
    IBidderLotDepositRepository depositRepository,
    IAuctionEventPublisher eventPublisher,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<ConfirmDealCommand>
{
    public async Task<Result> Handle(ConfirmDealCommand request, CancellationToken cancellationToken)
    {
        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        var nowUtc = DateTime.UtcNow;
        var result = lot.ConfirmDealByParticipant(request.ActorUserId, nowUtc);
        if (result.IsFailure)
        {
            return result.Error;
        }

        if (result.Value)
        {
            await ConfirmDealByCodeCommandHandler.ReleaseBothDepositsOnCompletionAsync(
                lot,
                depositRepository,
                eventPublisher,
                nowUtc,
                cancellationToken);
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

public sealed record CancelDealCommand(Guid LotId, Guid ActorUserId, string? Reason) : ICommand;

public sealed class CancelDealCommandHandler(
    IAuctionLotRepository lotRepository,
    IBidderLotDepositRepository depositRepository,
    IAuctionReferenceRepository referenceRepository,
    IAuctionEventPublisher eventPublisher,
    IAuctionRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : ICommandHandler<CancelDealCommand>
{
    public async Task<Result> Handle(CancelDealCommand request, CancellationToken cancellationToken)
    {
        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken);
        if (lot is null)
        {
            return AuctionErrors.LotNotFound(request.LotId);
        }

        var nowUtc = DateTime.UtcNow;
        var cancelResult = lot.CancelDeal(request.ActorUserId, nowUtc);
        if (cancelResult.IsFailure)
        {
            return cancelResult.Error;
        }

        await depositRepository.DeactivateByLotAsync(lot.Id, cancellationToken);

        var cancelledBySeller = cancelResult.Value == AuctionStatus.CancelledBySeller;
        var offenderId = cancelledBySeller ? lot.SellerId : lot.CurrentWinnerId!.Value;
        var offenderRole = cancelledBySeller ? DepositRole.Seller : DepositRole.Buyer;
        var innocentId = cancelledBySeller ? lot.CurrentWinnerId : lot.SellerId;
        var innocentRole = cancelledBySeller ? DepositRole.Buyer : DepositRole.Seller;

        var banUntilUtc = nowUtc.AddDays(AuctionLot.DefaultBanDays);
        var banReason = cancelledBySeller
            ? $"Отказ продавца от сделки по лоту {lot.Id}"
            : $"Отказ победителя от выкупа по лоту {lot.Id}";

        var offenderUser = await referenceRepository.GetUserAsync(offenderId, cancellationToken);
        if (offenderUser is not null)
        {
            offenderUser.SetAuctionBan(banUntilUtc, banReason);
        }

        await eventPublisher.PublishAsync(
            new CaptureDepositRequestedEvent(
                lot.Id,
                offenderId,
                offenderRole,
                banReason,
                $"deal-cancel-capture:{lot.Id}:{offenderId}",
                nowUtc),
            cancellationToken);

        if (innocentId.HasValue)
        {
            await eventPublisher.PublishAsync(
                new ReleaseDepositRequestedEvent(
                    lot.Id,
                    innocentId.Value,
                    innocentRole,
                    "Возврат задатка: сделка отменена второй стороной",
                    $"deal-cancel-release:{lot.Id}:{innocentId.Value}",
                    nowUtc),
                cancellationToken);
        }

        await eventPublisher.PublishAsync(
            new UserAuctionBanChangedEvent(offenderId, banUntilUtc, banReason, nowUtc),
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
