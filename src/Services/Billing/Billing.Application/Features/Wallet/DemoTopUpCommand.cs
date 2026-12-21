using Billing.Application.Abstractions;
using Billing.Application.DTOs;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using FluentValidation;

namespace Billing.Application.Features.Wallet;

public sealed record DemoTopUpCommand(
    Guid UserId,
    decimal Amount,
    string? IdempotencyKey = null) : ICommand<WalletDto>;

public sealed class DemoTopUpCommandValidator : AbstractValidator<DemoTopUpCommand>
{
    public DemoTopUpCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Amount)
            .GreaterThan(0m).WithMessage("Сумма пополнения должна быть больше 0.")
            .LessThanOrEqualTo(100_000m).WithMessage("Максимальная сумма одного демо-пополнения — $100,000.");
    }
}

public sealed class DemoTopUpCommandHandler(
    IWalletRepository walletRepository,
    IUnitOfWork unitOfWork,
    IPaymentGateway paymentGateway,
    IReceiptStore receiptStore) : ICommandHandler<DemoTopUpCommand, WalletDto>
{
    public async Task<Result<WalletDto>> Handle(DemoTopUpCommand request, CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var wallet = await walletRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        if (wallet is null)
        {
            wallet = Domain.Entities.Wallet.Create(request.UserId, nowUtc);
            await walletRepository.AddAsync(wallet, cancellationToken);
        }

        var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
            ? $"topup:{request.UserId}:{Guid.NewGuid():N}"
            : request.IdempotencyKey.Trim();

        var gatewayResult = await paymentGateway.TopUpAsync(
            request.UserId,
            request.Amount,
            wallet.Currency,
            idempotencyKey,
            cancellationToken);

        if (gatewayResult.IsFailure)
        {
            return gatewayResult.Error;
        }

        var topUpResult = wallet.TopUp(request.Amount, nowUtc);
        if (topUpResult.IsFailure)
        {
            return topUpResult.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var receipt = new TransactionReceipt(
            Id: Guid.NewGuid(),
            UserId: wallet.UserId,
            LotId: null,
            HoldId: null,
            Type: ReceiptType.TopUp,
            Amount: decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero),
            Currency: wallet.Currency,
            Description: "Демо-пополнение кошелька",
            IdempotencyKey: idempotencyKey,
            GatewayReference: gatewayResult.Value.GatewayReference,
            BalanceAfterAvailable: wallet.AvailableBalance,
            BalanceAfterFrozen: wallet.FrozenBalance,
            TimestampUtc: nowUtc);

        await receiptStore.AppendAsync(receipt, cancellationToken);

        return WalletDto.FromEntity(wallet, nowUtc);
    }
}
