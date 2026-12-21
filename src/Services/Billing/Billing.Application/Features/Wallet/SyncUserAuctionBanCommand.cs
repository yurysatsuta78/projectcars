using Billing.Domain.Entities;
using Billing.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace Billing.Application.Features.Wallet;

public sealed record SyncUserAuctionBanCommand(
    Guid UserId,
    DateTime? BannedUntilUtc,
    string? Reason) : ICommand;

public sealed class SyncUserAuctionBanCommandHandler(
    IUserBillingProfileRepository profileRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<SyncUserAuctionBanCommand>
{
    public async Task<Result> Handle(SyncUserAuctionBanCommand request, CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var profile = await profileRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        if (profile is null)
        {
            profile = UserBillingProfile.Create(request.UserId, nowUtc);
            await profileRepository.AddAsync(profile, cancellationToken);
        }

        profile.SetAuctionBan(request.BannedUntilUtc, request.Reason, nowUtc);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
