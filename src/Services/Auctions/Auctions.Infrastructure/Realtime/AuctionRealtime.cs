using Auctions.Application.Abstractions;
using Auctions.Application.DTOs;
using BuildingBlocks.Web.Extensions;
using Microsoft.AspNetCore.SignalR;

namespace Auctions.Infrastructure.Realtime;

public sealed class AuctionHub : Hub
{
    public const string FeedGroup = "auctions-feed";
    public static string LotGroup(Guid lotId) => $"lot-{lotId:D}";
    public static string UserGroup(Guid userId) => $"user-{userId:D}";

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.GetUserId();
        if (userId.HasValue)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId.Value));
        }

        await base.OnConnectedAsync();
    }

    public Task JoinLot(Guid lotId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, LotGroup(lotId));

    public Task LeaveLot(Guid lotId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, LotGroup(lotId));

    public Task JoinFeed() =>
        Groups.AddToGroupAsync(Context.ConnectionId, FeedGroup);

    public Task LeaveFeed() =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, FeedGroup);
}

public sealed class SignalRAuctionRealtimeNotifier(
    IHubContext<AuctionHub> hubContext) : IAuctionRealtimeNotifier
{
    public async Task NotifyBidPlacedAsync(BidPlacedNotification notification, CancellationToken cancellationToken = default)
    {
        await hubContext.Clients
            .Groups([AuctionHub.LotGroup(notification.LotId), AuctionHub.FeedGroup])
            .SendAsync("BidPlaced", notification, cancellationToken);
    }

    public Task NotifyBidRejectedAsync(
        Guid userId,
        BidRejectedNotification notification,
        CancellationToken cancellationToken = default) =>
        hubContext.Clients
            .Group(AuctionHub.UserGroup(userId))
            .SendAsync("BidRejected", notification, cancellationToken);

    public Task NotifyLotStatusChangedAsync(
        LotStatusChangedNotification notification,
        CancellationToken cancellationToken = default) =>
        hubContext.Clients
            .Groups([AuctionHub.LotGroup(notification.LotId), AuctionHub.FeedGroup])
            .SendAsync("LotStatusChanged", notification, cancellationToken);

    public Task NotifyQuestionUpdatedAsync(
        Guid lotId,
        LotQuestionDto question,
        CancellationToken cancellationToken = default) =>
        hubContext.Clients
            .Group(AuctionHub.LotGroup(lotId))
            .SendAsync("QuestionUpdated", question, cancellationToken);
}
