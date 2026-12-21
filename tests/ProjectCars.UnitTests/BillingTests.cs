using Billing.Application.Abstractions;
using Billing.Application.Features.Deposits;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using Billing.Infrastructure.Payments;
using BuildingBlocks.Domain;
using NSubstitute;
using Xunit;

namespace ProjectCars.UnitTests;

public sealed class BillingTests
{
    [Fact]
    public void Wallet_TopUp_Freeze_Release_And_Capture_WorkCorrectly()
    {
        var now = DateTime.UtcNow;
        var wallet = Wallet.Create(Guid.NewGuid(), now);

        Assert.True(wallet.TopUp(200m, now).IsSuccess);
        Assert.Equal(200m, wallet.AvailableBalance);
        Assert.Equal(0m, wallet.FrozenBalance);

        Assert.True(wallet.Freeze(DepositHold.FixedDepositAmount, now).IsSuccess);
        Assert.Equal(150m, wallet.AvailableBalance);
        Assert.Equal(50m, wallet.FrozenBalance);

        Assert.True(wallet.Release(DepositHold.FixedDepositAmount, now).IsSuccess);
        Assert.Equal(200m, wallet.AvailableBalance);
        Assert.Equal(0m, wallet.FrozenBalance);

        Assert.True(wallet.Freeze(DepositHold.FixedDepositAmount, now).IsSuccess);
        Assert.True(wallet.Capture(DepositHold.FixedDepositAmount, now).IsSuccess);
        Assert.Equal(150m, wallet.AvailableBalance);
        Assert.Equal(0m, wallet.FrozenBalance);
    }

    [Fact]
    public void Wallet_Freeze_Fails_WhenInsufficientFunds_Or_UserBanned()
    {
        var now = DateTime.UtcNow;
        var wallet = Wallet.Create(Guid.NewGuid(), now);
        wallet.TopUp(25m, now);

        var insufficient = wallet.Freeze(DepositHold.FixedDepositAmount, now);
        Assert.True(insufficient.IsFailure);
        Assert.Equal("Billing.InsufficientFunds", insufficient.Error.Code);

        wallet.TopUp(100m, now);
        wallet.SetAuctionBan(now.AddDays(30), "Нарушение правил", now);

        var banned = wallet.Freeze(DepositHold.FixedDepositAmount, now);
        Assert.True(banned.IsFailure);
        Assert.Equal("Billing.UserAuctionBanned", banned.Error.Code);

        // Admin unbans early
        wallet.SetAuctionBan(null, null, now);
        Assert.True(wallet.Freeze(DepositHold.FixedDepositAmount, now).IsSuccess);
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
    public async Task FreezeDepositCommand_IsIdempotent_AndWritesReceipt()
    {
        var userId = Guid.NewGuid();
        var lotId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var wallet = Wallet.Create(userId, now);
        wallet.TopUp(500m, now);

        var walletRepo = Substitute.For<IWalletRepository>();
        walletRepo.GetByUserIdAsync(userId, Arg.Any<CancellationToken>()).Returns(wallet);

        DepositHold? storedHold = null;
        var holdRepo = Substitute.For<IDepositHoldRepository>();
        holdRepo.GetByIdempotencyKeyAsync("idem-1", Arg.Any<CancellationToken>())
            .Returns(_ => storedHold);
        holdRepo.When(r => r.AddAsync(Arg.Any<DepositHold>(), Arg.Any<CancellationToken>()))
            .Do(ci => storedHold = ci.Arg<DepositHold>());

        var uow = Substitute.For<IUnitOfWork>();
        var receiptStore = Substitute.For<IReceiptStore>();
        IPaymentGateway gateway = new DemoPaymentGateway();

        var handler = new FreezeDepositCommandHandler(walletRepo, holdRepo, uow, gateway, receiptStore);

        var first = await handler.Handle(
            new FreezeDepositCommand(lotId, userId, DepositHoldRole.Buyer, 50m, "idem-1"),
            CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.Equal(450m, wallet.AvailableBalance);
        Assert.Equal(50m, wallet.FrozenBalance);

        // Second call with same IdempotencyKey must not freeze again
        var second = await handler.Handle(
            new FreezeDepositCommand(lotId, userId, DepositHoldRole.Buyer, 50m, "idem-1"),
            CancellationToken.None);

        Assert.True(second.IsSuccess);
        Assert.Equal(first.Value.HoldId, second.Value.HoldId);
        Assert.Equal(450m, wallet.AvailableBalance);
        Assert.Equal(50m, wallet.FrozenBalance);
        await receiptStore.Received(1).AppendAsync(Arg.Any<TransactionReceipt>(), Arg.Any<CancellationToken>());
    }
}
