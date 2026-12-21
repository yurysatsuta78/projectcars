using Billing.Application.Abstractions;
using Billing.Application.DTOs;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Errors;
using Billing.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;

namespace Billing.Application.Features.Checkout;

public sealed record CreateOrGetPaymentSessionCommand(
    Guid CorrelationId,
    Guid LotId,
    Guid? BidId,
    Guid UserId,
    DepositHoldRole Role,
    decimal Amount,
    string IdempotencyKey) : ICommand<PaymentSessionDto>;

public sealed class CreateOrGetPaymentSessionCommandHandler(
    IUserBillingProfileRepository profileRepository,
    IDepositHoldRepository depositHoldRepository,
    IPaymentSessionRepository sessionRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<CreateOrGetPaymentSessionCommand, PaymentSessionDto>
{
    public async Task<Result<PaymentSessionDto>> Handle(
        CreateOrGetPaymentSessionCommand request,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        var profile = await profileRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        if (profile is not null && profile.IsAuctionBanned(nowUtc))
        {
            return BillingErrors.UserAuctionBanned(profile.AuctionBannedUntilUtc!.Value);
        }

        // If user already has an active hold for this (lot, role), no new checkout is needed
        var existingHold = await depositHoldRepository.GetActiveHoldAsync(
            request.UserId,
            request.LotId,
            request.Role,
            cancellationToken);

        if (existingHold is not null)
        {
            return new PaymentSessionDto(
                SessionId: existingHold.PaymentSessionId ?? existingHold.Id,
                LotId: existingHold.LotId,
                BidId: request.BidId,
                Role: existingHold.Role.ToString(),
                Amount: existingHold.Amount,
                Currency: existingHold.Currency,
                Status: PaymentSessionStatus.Authorized.ToString(),
                CheckoutUrl: string.Empty,
                CardLast4: existingHold.CardLast4,
                FailureReason: null,
                ExpiresAtUtc: nowUtc,
                CreatedAtUtc: existingHold.CreatedAtUtc,
                AlreadyAuthorized: true,
                ExistingHoldId: existingHold.Id);
        }

        // If a pending session already exists with the same idempotency key, reuse it
        var existingSession = await sessionRepository.GetByIdempotencyKeyAsync(
            request.IdempotencyKey,
            cancellationToken);

        if (existingSession is not null &&
            existingSession.Status == PaymentSessionStatus.Pending &&
            existingSession.ExpiresAtUtc > nowUtc)
        {
            if (request.BidId.HasValue && !existingSession.BidId.HasValue)
            {
                existingSession.AttachBidId(request.BidId);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return PaymentSessionDto.FromEntity(existingSession);
        }

        // Generate a fresh key if the previous session was declined/cancelled/expired so the user can retry
        var effectiveKey = existingSession is null
            ? request.IdempotencyKey
            : $"{request.IdempotencyKey}:retry:{Guid.NewGuid():N}";

        var sessionResult = PaymentSession.Create(
            request.CorrelationId,
            request.UserId,
            request.LotId,
            request.BidId,
            request.Role,
            request.Amount,
            effectiveKey,
            nowUtc);

        if (sessionResult.IsFailure)
        {
            return sessionResult.Error;
        }

        var session = sessionResult.Value;
        await sessionRepository.AddAsync(session, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return PaymentSessionDto.FromEntity(session);
    }
}

public sealed record GetPaymentSessionQuery(Guid SessionId, Guid UserId) : IQuery<PaymentSessionDto>;

public sealed class GetPaymentSessionQueryHandler(
    IPaymentSessionRepository sessionRepository) : IQueryHandler<GetPaymentSessionQuery, PaymentSessionDto>
{
    public async Task<Result<PaymentSessionDto>> Handle(
        GetPaymentSessionQuery request,
        CancellationToken cancellationToken)
    {
        var session = await sessionRepository.GetByIdAsync(request.SessionId, cancellationToken);
        if (session is null || session.UserId != request.UserId)
        {
            return BillingErrors.PaymentSessionNotFound(request.SessionId);
        }

        return PaymentSessionDto.FromEntity(session);
    }
}

public sealed record ProcessCheckoutWebhookCommand(
    Guid SessionId,
    Guid UserId,
    bool Cancelled,
    string? CardNumber,
    string? Expiry,
    string? Cvc,
    string? CardHolder) : ICommand<CheckoutWebhookResultDto>;

public sealed class ProcessCheckoutWebhookCommandHandler(
    IPaymentSessionRepository sessionRepository,
    IDepositHoldRepository depositHoldRepository,
    IPaymentGateway paymentGateway,
    IReceiptStore receiptStore,
    IBillingEventPublisher eventPublisher,
    IUnitOfWork unitOfWork) : ICommandHandler<ProcessCheckoutWebhookCommand, CheckoutWebhookResultDto>
{
    public async Task<Result<CheckoutWebhookResultDto>> Handle(
        ProcessCheckoutWebhookCommand request,
        CancellationToken cancellationToken)
    {
        var session = await sessionRepository.GetByIdAsync(request.SessionId, cancellationToken);
        if (session is null || session.UserId != request.UserId)
        {
            return BillingErrors.PaymentSessionNotFound(request.SessionId);
        }

        if (session.Status != PaymentSessionStatus.Pending)
        {
            return BillingErrors.PaymentSessionNotPending(session.Status.ToString());
        }

        var nowUtc = DateTime.UtcNow;
        var contractRole = session.Role == DepositHoldRole.Seller ? DepositRole.Seller : DepositRole.Buyer;

        if (request.Cancelled)
        {
            var cancelRes = session.MarkCancelled(nowUtc);
            if (cancelRes.IsFailure) return cancelRes.Error;

            await eventPublisher.PublishAsync(
                new DepositFreezeFailedEvent(
                    session.CorrelationId,
                    session.LotId,
                    session.BidId,
                    session.UserId,
                    contractRole,
                    session.Amount,
                    "Billing.PaymentCancelled",
                    "Оплата задатка отменена пользователем на странице платёжного шлюза.",
                    nowUtc),
                cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return new CheckoutWebhookResultDto(
                session.Id,
                session.LotId,
                session.Status.ToString(),
                null,
                "Оплата отменена.");
        }

        var authResult = await paymentGateway.AuthorizeCardHoldAsync(
            request.CardNumber ?? string.Empty,
            request.Expiry ?? string.Empty,
            request.Cvc ?? string.Empty,
            request.CardHolder ?? string.Empty,
            session.Amount,
            session.Currency,
            session.IdempotencyKey,
            cancellationToken);

        if (authResult.IsFailure)
        {
            var digits = new string((request.CardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
            var last4 = digits.Length >= 4 ? digits[^4..] : null;

            // Validation errors (bad format) let the user fix the card input without killing the session
            if (authResult.Error.Type == ErrorType.Validation)
            {
                return authResult.Error;
            }

            session.MarkDeclined(authResult.Error.Description, last4, nowUtc);

            await eventPublisher.PublishAsync(
                new DepositFreezeFailedEvent(
                    session.CorrelationId,
                    session.LotId,
                    session.BidId,
                    session.UserId,
                    contractRole,
                    session.Amount,
                    authResult.Error.Code,
                    authResult.Error.Description,
                    nowUtc),
                cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return new CheckoutWebhookResultDto(
                session.Id,
                session.LotId,
                session.Status.ToString(),
                last4,
                authResult.Error.Description);
        }

        var gw = authResult.Value;
        var markResult = session.MarkAuthorized(gw.CardLast4, nowUtc);
        if (markResult.IsFailure)
        {
            return markResult.Error;
        }

        var holdResult = DepositHold.Create(
            session.UserId,
            session.LotId,
            session.Role,
            session.Amount,
            session.IdempotencyKey,
            gw.GatewayReference,
            gw.CardLast4,
            session.Id,
            nowUtc);

        if (holdResult.IsFailure)
        {
            return holdResult.Error;
        }

        var hold = holdResult.Value;
        await depositHoldRepository.AddAsync(hold, cancellationToken);

        await eventPublisher.PublishAsync(
            new DepositFrozenEvent(
                session.CorrelationId,
                session.LotId,
                session.BidId,
                session.UserId,
                contractRole,
                hold.Amount,
                hold.Id,
                nowUtc),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var roleLabel = session.Role == DepositHoldRole.Seller ? "продавца" : "участника";
        var receipt = new TransactionReceipt(
            Id: Guid.NewGuid(),
            UserId: session.UserId,
            LotId: session.LotId,
            HoldId: hold.Id,
            Type: ReceiptType.Freeze,
            Amount: hold.Amount,
            Currency: hold.Currency,
            Description: $"Холд задатка {roleLabel} по карте •••• {gw.CardLast4}",
            IdempotencyKey: session.IdempotencyKey,
            CardLast4: gw.CardLast4,
            GatewayReference: gw.GatewayReference,
            TimestampUtc: nowUtc);

        await receiptStore.AppendAsync(receipt, cancellationToken);

        return new CheckoutWebhookResultDto(
            session.Id,
            session.LotId,
            session.Status.ToString(),
            gw.CardLast4,
            $"Задаток ${hold.Amount:F0} успешно заморожен на карте •••• {gw.CardLast4}.");
    }
}
