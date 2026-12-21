using Billing.Application.DTOs;
using Billing.Domain.Entities;
using Billing.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace Billing.Application.Features.Wallet;

public sealed record GetWalletQuery(Guid UserId) : IQuery<WalletDto>;

public sealed class GetWalletQueryHandler(
    IWalletRepository walletRepository,
    IUnitOfWork unitOfWork) : IQueryHandler<GetWalletQuery, WalletDto>
{
    public async Task<Result<WalletDto>> Handle(GetWalletQuery request, CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var wallet = await walletRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        if (wallet is null)
        {
            wallet = Domain.Entities.Wallet.Create(request.UserId, nowUtc);
            await walletRepository.AddAsync(wallet, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return WalletDto.FromEntity(wallet, nowUtc);
    }
}
