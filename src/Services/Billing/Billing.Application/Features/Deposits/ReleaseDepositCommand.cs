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

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var cardSuffix = string.IsNullOrWhiteSpace(hold.CardLast4) ? string.Empty : $" на карту •••• {hold.CardLast4}";
        var receipt = new TransactionReceipt(
            Id: Guid.NewGuid(),
            UserId: hold.UserId,
            LotId: request.LotId,
            HoldId: hold.Id,
            Type: ReceiptType.Release,
            Amount: hold.Amount,
            Currency: hold.Currency,
            Description: string.IsNullOrWhiteSpace(request.Reason)
                ? $"Возврат задатка{cardSuffix}"
                : $"{request.Reason}{cardSuffix}",
            IdempotencyKey: request.IdempotencyKey,
            CardLast4: hold.CardLast4,
            GatewayReference: gatewayResult.Value.GatewayReference,
            TimestampUtc: nowUtc);

        await receiptStore.AppendAsync(receipt, cancellationToken);
        return Result.Success();
    }
}
