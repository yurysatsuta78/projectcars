using Billing.Application.Abstractions;
using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace Billing.Application.Features.Deposits;

public sealed record CaptureDepositCommand(
    Guid LotId,
    Guid UserId,
    DepositHoldRole Role,
    string Reason,
    string IdempotencyKey) : ICommand;

public sealed class CaptureDepositCommandHandler(
    IDepositHoldRepository depositHoldRepository,
    IUnitOfWork unitOfWork,
    IPaymentGateway paymentGateway,
    IReceiptStore receiptStore) : ICommandHandler<CaptureDepositCommand>
{
    public async Task<Result> Handle(CaptureDepositCommand request, CancellationToken cancellationToken)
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
        var gatewayResult = await paymentGateway.CaptureHoldAsync(
            hold.GatewayReference ?? hold.Id.ToString("N"),
            hold.Amount,
            request.IdempotencyKey,
            cancellationToken);

        if (gatewayResult.IsFailure)
        {
            return gatewayResult.Error;
        }

        var captureHoldResult = hold.Capture(request.Reason, nowUtc);
        if (captureHoldResult.IsFailure)
        {
            return captureHoldResult.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var cardSuffix = string.IsNullOrWhiteSpace(hold.CardLast4) ? string.Empty : $" (карта •••• {hold.CardLast4})";
        var receipt = new TransactionReceipt(
            Id: Guid.NewGuid(),
            UserId: hold.UserId,
            LotId: request.LotId,
            HoldId: hold.Id,
            Type: ReceiptType.Capture,
            Amount: hold.Amount,
            Currency: hold.Currency,
            Description: string.IsNullOrWhiteSpace(request.Reason)
                ? $"Списание задатка за нарушение правил аукциона{cardSuffix}"
                : $"{request.Reason}{cardSuffix}",
            IdempotencyKey: request.IdempotencyKey,
            CardLast4: hold.CardLast4,
            GatewayReference: gatewayResult.Value.GatewayReference,
            TimestampUtc: nowUtc);

        await receiptStore.AppendAsync(receipt, cancellationToken);
        return Result.Success();
    }
}
