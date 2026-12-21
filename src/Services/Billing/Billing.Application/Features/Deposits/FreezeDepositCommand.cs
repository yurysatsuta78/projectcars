using Billing.Application.Abstractions;
using Billing.Application.DTOs;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace Billing.Application.Features.Deposits;

public sealed record FreezeDepositCommand(
    Guid LotId,
    Guid UserId,
    DepositHoldRole Role,
    decimal Amount,
    string IdempotencyKey) : ICommand<FreezeDepositResult>;

public sealed class FreezeDepositCommandHandler(
    IWalletRepository walletRepository,
    IDepositHoldRepository depositHoldRepository,
    IUnitOfWork unitOfWork,
    IPaymentGateway paymentGateway,
    IReceiptStore receiptStore) : ICommandHandler<FreezeDepositCommand, FreezeDepositResult>
{
    public async Task<Result<FreezeDepositResult>> Handle(
        FreezeDepositCommand request,
        CancellationToken cancellationToken)
    {
        var existingByKey = await depositHoldRepository.GetByIdempotencyKeyAsync(
            request.IdempotencyKey,
            cancellationToken);

        if (existingByKey is not null)
        {
            return new FreezeDepositResult(existingByKey.Id, existingByKey.Amount, existingByKey.CreatedAtUtc);
        }

        var existingActive = await depositHoldRepository.GetActiveHoldAsync(
            request.UserId,
            request.LotId,
            request.Role,
            cancellationToken);

        if (existingActive is not null)
        {
            return new FreezeDepositResult(existingActive.Id, existingActive.Amount, existingActive.CreatedAtUtc);
        }

        var nowUtc = DateTime.UtcNow;
        var wallet = await walletRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        if (wallet is null)
        {
            wallet = Domain.Entities.Wallet.Create(request.UserId, nowUtc);
            await walletRepository.AddAsync(wallet, cancellationToken);
        }

        var freezeResult = wallet.Freeze(request.Amount, nowUtc);
        if (freezeResult.IsFailure)
        {
            return freezeResult.Error;
        }

        var gatewayResult = await paymentGateway.AuthorizeHoldAsync(
            request.UserId,
            request.LotId,
            request.Amount,
            wallet.Currency,
            request.IdempotencyKey,
            cancellationToken);

        if (gatewayResult.IsFailure)
        {
            return gatewayResult.Error;
        }

        var holdResult = DepositHold.Create(
            request.UserId,
            request.LotId,
            request.Role,
            request.Amount,
            request.IdempotencyKey,
            gatewayResult.Value.GatewayReference,
            nowUtc);

        if (holdResult.IsFailure)
        {
            return holdResult.Error;
        }

        var hold = holdResult.Value;
        await depositHoldRepository.AddAsync(hold, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var roleLabel = request.Role == DepositHoldRole.Seller ? "продавца" : "участника";
        var receipt = new TransactionReceipt(
            Id: Guid.NewGuid(),
            UserId: wallet.UserId,
            LotId: request.LotId,
            HoldId: hold.Id,
            Type: ReceiptType.Freeze,
            Amount: hold.Amount,
            Currency: wallet.Currency,
            Description: $"Заморозка задатка {roleLabel} по лоту",
            IdempotencyKey: request.IdempotencyKey,
            GatewayReference: hold.GatewayReference,
            BalanceAfterAvailable: wallet.AvailableBalance,
            BalanceAfterFrozen: wallet.FrozenBalance,
            TimestampUtc: nowUtc);

        await receiptStore.AppendAsync(receipt, cancellationToken);

        return new FreezeDepositResult(hold.Id, hold.Amount, nowUtc);
    }
}
