using Billing.Application.Abstractions;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace Billing.Application.Features.Deposits;

public sealed record ReleaseDepositCommand(
    Guid LotId,
    Guid UserId,
    DepositHoldRole Role,
    string Reason,
    string IdempotencyKey) : ICommand;

public sealed class ReleaseDepositCommandHandler(
    IWalletRepository walletRepository,
    IDepositHoldRepository depositHoldRepository,
    IUnitOfWork unitOfWork,
    IPaymentGateway paymentGateway,
    IReceiptStore receiptStore) : ICommandHandler<ReleaseDepositCommand>
{
    public async Task<Result> Handle(ReleaseDepositCommand request, CancellationToken cancellationToken)
    {
        var hold = await depositHoldRepository.GetActiveHoldAsync(
            request.UserId,
            request.LotId,
            request.Role,
            cancellationToken);

        if (hold is null)
        {
            // Idempotent no-op if already released/captured
            return Result.Success();
        }

        var wallet = await walletRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        if (wallet is null)
        {
            return Result.Success();
        }

        var nowUtc = DateTime.UtcNow;
        var gatewayResult = await paymentGateway.ReleaseHoldAsync(
            hold.GatewayReference ?? hold.Id.ToString("N"),
            hold.Amount,
            request.IdempotencyKey,
            cancellationToken);

        if (gatewayResult.IsFailure)
        {
            return gatewayResult.Error;
        }

        var releaseHoldResult = hold.Release(request.Reason, nowUtc);
        if (releaseHoldResult.IsFailure)
        {
            return releaseHoldResult.Error;
        }

        var releaseWalletResult = wallet.Release(hold.Amount, nowUtc);
        if (releaseWalletResult.IsFailure)
        {
            return releaseWalletResult.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var receipt = new TransactionReceipt(
            Id: Guid.NewGuid(),
            UserId: wallet.UserId,
            LotId: request.LotId,
            HoldId: hold.Id,
            Type: ReceiptType.Release,
            Amount: hold.Amount,
            Currency: wallet.Currency,
            Description: string.IsNullOrWhiteSpace(request.Reason)
                ? "Возврат задатка по лоту"
                : request.Reason,
            IdempotencyKey: request.IdempotencyKey,
            GatewayReference: gatewayResult.Value.GatewayReference,
            BalanceAfterAvailable: wallet.AvailableBalance,
            BalanceAfterFrozen: wallet.FrozenBalance,
            TimestampUtc: nowUtc);

        await receiptStore.AppendAsync(receipt, cancellationToken);
        return Result.Success();
    }
}
