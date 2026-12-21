using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using MediatR;

namespace Billing.Application.Features.Deposits;

public sealed record ProcessAuctionEndedCommand(
    Guid LotId,
    Guid SellerId,
    Guid? WinnerId,
    IReadOnlyList<Guid> LoserUserIds,
    bool ReleaseSellerDeposit,
    string OutcomeName) : ICommand;

public sealed class ProcessAuctionEndedCommandHandler(
    IDepositHoldRepository depositHoldRepository,
    ISender sender) : ICommandHandler<ProcessAuctionEndedCommand>
{
    public async Task<Result> Handle(ProcessAuctionEndedCommand request, CancellationToken cancellationToken)
    {
        var activeHolds = await depositHoldRepository.GetActiveHoldsByLotAsync(request.LotId, cancellationToken);
        var loserSet = request.LoserUserIds.ToHashSet();

        foreach (var hold in activeHolds)
        {
            var shouldRelease = hold.Role switch
            {
                DepositHoldRole.Buyer =>
                    loserSet.Contains(hold.UserId) ||
                    (request.WinnerId is null || hold.UserId != request.WinnerId.Value),
                DepositHoldRole.Seller => request.ReleaseSellerDeposit,
                _ => false
            };

            if (!shouldRelease)
            {
                continue;
            }

            var reason = hold.Role == DepositHoldRole.Seller
                ? $"Возврат задатка продавца по итогам аукциона ({request.OutcomeName})"
                : $"Возврат задатка участника по завершении аукциона ({request.OutcomeName})";

            var releaseResult = await sender.Send(
                new ReleaseDepositCommand(
                    request.LotId,
                    hold.UserId,
                    hold.Role,
                    reason,
                    $"auction-end-release:{request.LotId}:{hold.UserId}:{hold.Role}"),
                cancellationToken);

            if (releaseResult.IsFailure)
            {
                return releaseResult;
            }
        }

        return Result.Success();
    }
}
