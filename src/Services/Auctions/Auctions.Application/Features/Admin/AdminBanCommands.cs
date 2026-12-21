using Auctions.Application.Abstractions;
using Auctions.Application.DTOs;
using Auctions.Domain.Errors;
using Auctions.Domain.Repositories;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;

namespace Auctions.Application.Features.Admin;

public sealed record UpdateUserAuctionBanCommand(
    Guid UserId,
    DateTime? BannedUntilUtc,
    string? Reason) : ICommand;

public sealed class UpdateUserAuctionBanCommandHandler(
    IAuctionReferenceRepository referenceRepository,
    IAuctionEventPublisher eventPublisher,
    IUnitOfWork unitOfWork) : ICommandHandler<UpdateUserAuctionBanCommand>
{
    public async Task<Result> Handle(UpdateUserAuctionBanCommand request, CancellationToken cancellationToken)
    {
        var user = await referenceRepository.GetUserAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            return AuctionErrors.UserNotFound(request.UserId);
        }

        var nowUtc = DateTime.UtcNow;
        var effectiveUntil = request.BannedUntilUtc.HasValue && request.BannedUntilUtc.Value > nowUtc
            ? DateTime.SpecifyKind(request.BannedUntilUtc.Value, DateTimeKind.Utc)
            : (DateTime?)null;

        user.SetAuctionBan(effectiveUntil, request.Reason);

        await eventPublisher.PublishAsync(
            new UserAuctionBanChangedEvent(request.UserId, effectiveUntil, request.Reason, nowUtc),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

public sealed record GetBannedUsersQuery() : IQuery<IReadOnlyList<BannedUserDto>>;

public sealed class GetBannedUsersQueryHandler(
    IAuctionReferenceRepository referenceRepository) : IQueryHandler<GetBannedUsersQuery, IReadOnlyList<BannedUserDto>>
{
    public async Task<Result<IReadOnlyList<BannedUserDto>>> Handle(
        GetBannedUsersQuery request,
        CancellationToken cancellationToken)
    {
        var bannedUsers = await referenceRepository.GetBannedUsersAsync(DateTime.UtcNow, cancellationToken);
        var dtos = bannedUsers
            .Where(u => u.AuctionBannedUntilUtc.HasValue)
            .Select(u => new BannedUserDto(
                u.Id,
                u.FullName,
                u.PhoneNumber,
                u.AuctionBannedUntilUtc!.Value,
                u.BanReason))
            .ToList();

        return dtos;
    }
}
