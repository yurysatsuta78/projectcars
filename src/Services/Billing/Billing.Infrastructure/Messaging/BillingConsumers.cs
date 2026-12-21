using Billing.Application.Abstractions;
using Billing.Application.Features.Checkout;
using Billing.Application.Features.Deposits;
using Billing.Application.Features.Wallet;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using MassTransit;
using MediatR;

namespace Billing.Infrastructure.Messaging;

public sealed class MassTransitBillingEventPublisher(IPublishEndpoint publishEndpoint) : IBillingEventPublisher
{
    public Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class =>
        publishEndpoint.Publish(message, cancellationToken);
}

public sealed class UserRegisteredConsumer(
    IUserBillingProfileRepository profileRepository,
    IUnitOfWork unitOfWork) : IConsumer<UserRegisteredEvent>
{
    public async Task Consume(ConsumeContext<UserRegisteredEvent> context)
    {
        var existing = await profileRepository.GetByUserIdAsync(context.Message.UserId, context.CancellationToken);
        if (existing is not null)
        {
            return;
        }

        await profileRepository.AddAsync(
            UserBillingProfile.Create(context.Message.UserId, DateTime.UtcNow),
            context.CancellationToken);
        await unitOfWork.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class FreezeDepositRequestedConsumer(
    ISender sender,
    IPublishEndpoint publishEndpoint) : IConsumer<FreezeDepositRequestedEvent>
{
    public async Task Consume(ConsumeContext<FreezeDepositRequestedEvent> context)
    {
        var msg = context.Message;
        var role = msg.Role == DepositRole.Seller ? DepositHoldRole.Seller : DepositHoldRole.Buyer;

        var result = await sender.Send(
            new CreateOrGetPaymentSessionCommand(
                msg.CorrelationId,
                msg.LotId,
                msg.BidId,
                msg.UserId,
                role,
                msg.Amount,
                msg.IdempotencyKey),
            context.CancellationToken);

        if (result.IsFailure)
        {
            await publishEndpoint.Publish(
                new DepositFreezeFailedEvent(
                    msg.CorrelationId,
                    msg.LotId,
                    msg.BidId,
                    msg.UserId,
                    msg.Role,
                    msg.Amount,
                    result.Error.Code,
                    result.Error.Description,
                    DateTime.UtcNow),
                context.CancellationToken);
            return;
        }

        // If user already has an active card hold on this lot, complete immediately without checkout
        if (result.Value.AlreadyAuthorized && result.Value.ExistingHoldId.HasValue)
        {
            await publishEndpoint.Publish(
                new DepositFrozenEvent(
                    msg.CorrelationId,
                    msg.LotId,
                    msg.BidId,
                    msg.UserId,
                    msg.Role,
                    result.Value.Amount,
                    result.Value.ExistingHoldId.Value,
                    DateTime.UtcNow),
                context.CancellationToken);
        }
        // Otherwise PaymentSession is Pending and awaits user card input on /checkout/:sessionId
    }
}

public sealed class AuctionEndedConsumer(ISender sender) : IConsumer<AuctionEndedEvent>
{
    public async Task Consume(ConsumeContext<AuctionEndedEvent> context)
    {
        var msg = context.Message;
        var result = await sender.Send(
            new ProcessAuctionEndedCommand(
                msg.LotId,
                msg.SellerId,
                msg.WinnerId,
                msg.LoserUserIds,
                msg.ReleaseSellerDeposit,
                msg.Outcome.ToString()),
            context.CancellationToken);

        if (result.IsFailure)
        {
            throw new InvalidOperationException($"Failed to process AuctionEndedEvent for lot {msg.LotId}: {result.Error.Description}");
        }
    }
}

public sealed class ReleaseDepositRequestedConsumer(ISender sender) : IConsumer<ReleaseDepositRequestedEvent>
{
    public async Task Consume(ConsumeContext<ReleaseDepositRequestedEvent> context)
    {
        var msg = context.Message;
        var role = msg.Role == DepositRole.Seller ? DepositHoldRole.Seller : DepositHoldRole.Buyer;

        var result = await sender.Send(
            new ReleaseDepositCommand(msg.LotId, msg.UserId, role, msg.Reason, msg.IdempotencyKey),
            context.CancellationToken);

        if (result.IsFailure)
        {
            throw new InvalidOperationException($"Failed to release deposit for lot {msg.LotId}: {result.Error.Description}");
        }
    }
}

public sealed class CaptureDepositRequestedConsumer(ISender sender) : IConsumer<CaptureDepositRequestedEvent>
{
    public async Task Consume(ConsumeContext<CaptureDepositRequestedEvent> context)
    {
        var msg = context.Message;
        var role = msg.Role == DepositRole.Seller ? DepositHoldRole.Seller : DepositHoldRole.Buyer;

        var result = await sender.Send(
            new CaptureDepositCommand(msg.LotId, msg.UserId, role, msg.Reason, msg.IdempotencyKey),
            context.CancellationToken);

        if (result.IsFailure)
        {
            throw new InvalidOperationException($"Failed to capture deposit for lot {msg.LotId}: {result.Error.Description}");
        }
    }
}

public sealed class UserAuctionBanChangedConsumer(ISender sender) : IConsumer<UserAuctionBanChangedEvent>
{
    public async Task Consume(ConsumeContext<UserAuctionBanChangedEvent> context)
    {
        var msg = context.Message;
        await sender.Send(
            new SyncUserAuctionBanCommand(msg.UserId, msg.BannedUntilUtc, msg.Reason),
            context.CancellationToken);
    }
}
