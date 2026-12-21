using Billing.Application.Abstractions;
using Billing.Application.Features.Checkout;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using Billing.Infrastructure.Payments;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using NSubstitute;
using Xunit;

namespace ProjectCars.UnitTests;

public sealed class BillingTests
{
    [Fact]
    public void PaymentSession_Lifecycle_Authorize_Decline_Cancel()
    {
        var now = DateTime.UtcNow;
        var sessionRes = PaymentSession.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            DepositHoldRole.Buyer,
            DepositHold.FixedDepositAmount,
            "buyer-deposit:1",
            now);

        Assert.True(sessionRes.IsSuccess);
        var session = sessionRes.Value;
        Assert.Equal(PaymentSessionStatus.Pending, session.Status);

        Assert.True(session.MarkAuthorized("4242", now).IsSuccess);
        Assert.Equal(PaymentSessionStatus.Authorized, session.Status);
        Assert.Equal("4242", session.CardLast4);

        // Cannot transition again once finalized
        Assert.True(session.MarkCancelled(now).IsFailure);
    }

    [Fact]
    public async Task DemoPaymentGateway_AuthorizesValidCard_AndDeclinesTestDeclineCard()
    {
        var gateway = new DemoPaymentGateway();

        var ok = await gateway.AuthorizeCardHoldAsync(
            "4242 4242 4242 4242",
            "12/29",
            "123",
            "IVAN IVANOV",
            50m,
            "USD",
            "key-ok");

        Assert.True(ok.IsSuccess);
        Assert.Equal("4242", ok.Value.CardLast4);

        var declined = await gateway.AuthorizeCardHoldAsync(
            DemoPaymentGateway.DeclineTestCard,
            "12/29",
            "123",
            "IVAN IVANOV",
            50m,
            "USD",
            "key-decline");

        Assert.True(declined.IsFailure);
        Assert.Equal("Billing.CardDeclined", declined.Error.Code);

        var invalidCvc = await gateway.AuthorizeCardHoldAsync(
            "4242 4242 4242 4242",
            "12/29",
            "12",
            "IVAN IVANOV",
            50m,
            "USD",
            "key-bad-cvc");

        Assert.True(invalidCvc.IsFailure);
        Assert.Equal("Billing.InvalidCardData", invalidCvc.Error.Code);
    }

    [Fact]
    public void DepositHold_CannotTransition_AfterTerminalState()
    {
        var now = DateTime.UtcNow;
        var holdResult = DepositHold.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DepositHoldRole.Buyer,
            DepositHold.FixedDepositAmount,
            "key-1",
            "gw-1",
            "4242",
            Guid.NewGuid(),
            now);

        Assert.True(holdResult.IsSuccess);
        var hold = holdResult.Value;

        Assert.True(hold.Release("Auction ended", now).IsSuccess);
        Assert.Equal(DepositHoldStatus.Released, hold.Status);

        var captureAfterRelease = hold.Capture("Late capture", now);
        Assert.True(captureAfterRelease.IsFailure);
        Assert.Equal("Billing.DepositHoldAlreadyResolved", captureAfterRelease.Error.Code);
    }

    [Fact]
    public async Task ProcessCheckoutWebhook_AuthorizesCard_CreatesHold_WritesReceipt_AndPublishesEvent()
    {
        var userId = Guid.NewGuid();
        var lotId = Guid.NewGuid();
        var bidId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var session = PaymentSession.Create(
            Guid.NewGuid(),
            userId,
            lotId,
            bidId,
            DepositHoldRole.Buyer,
            50m,
            "buyer-deposit:lot:user",
            now).Value;

        var sessionRepo = Substitute.For<IPaymentSessionRepository>();
        sessionRepo.GetByIdAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);

        var holdRepo = Substitute.For<IDepositHoldRepository>();
        var receiptStore = Substitute.For<IReceiptStore>();
        var publisher = Substitute.For<IBillingEventPublisher>();
        var uow = Substitute.For<IUnitOfWork>();
        IPaymentGateway gateway = new DemoPaymentGateway();

        var handler = new ProcessCheckoutWebhookCommandHandler(
            sessionRepo, holdRepo, gateway, receiptStore, publisher, uow);

        var result = await handler.Handle(
            new ProcessCheckoutWebhookCommand(session.Id, userId, false, "4242424242424242", "12/29", "777", "PETR PETROV"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Authorized", result.Value.Status);
        Assert.Equal("4242", result.Value.CardLast4);
        await holdRepo.Received(1).AddAsync(Arg.Any<DepositHold>(), Arg.Any<CancellationToken>());
        await receiptStore.Received(1).AppendAsync(Arg.Is<TransactionReceipt>(r => r.CardLast4 == "4242" && r.Type == ReceiptType.Freeze), Arg.Any<CancellationToken>());
        await publisher.Received(1).PublishAsync(Arg.Any<DepositFrozenEvent>(), Arg.Any<CancellationToken>());
    }
}
