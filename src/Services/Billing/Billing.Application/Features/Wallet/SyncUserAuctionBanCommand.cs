using Billing.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace Billing.Application.Features.Wallet;

public sealed record SyncUserAuctionBanCommand(
    Guid UserId,
    DateTime? BannedUntilUtc,
    string? Reason) : ICommand;

public sealed class SyncUserAuctionBanCommandHandler(
    IWalletRepository walletRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<SyncUserAuctionBanCommand>
{
    public async Task<Result> Handle(SyncUserAuctionBanCommand request, CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var wallet = await walletRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        if (wallet is null)
        {
            wallet = Domain.Entities.Wallet.Create(request.UserId, nowUtc);
            await walletRepository.AddAsync(wallet, cancellationToken);
        }

        wallet.SetAuctionBan(request.BannedUntilUtc, request.Reason, nowUtc);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
