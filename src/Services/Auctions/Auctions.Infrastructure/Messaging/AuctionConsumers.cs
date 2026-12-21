using Auctions.Application.Abstractions;
using Auctions.Application.Features.Bidding;
using Auctions.Domain.Entities;
using Auctions.Infrastructure.Persistence;
using BuildingBlocks.Contracts.Events;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Auctions.Infrastructure.Messaging;

public sealed class MassTransitAuctionEventPublisher(IPublishEndpoint publishEndpoint) : IAuctionEventPublisher
{
    public Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class =>
        publishEndpoint.Publish(message, cancellationToken);
}

public sealed class DepositFrozenConsumer(ISender sender) : IConsumer<DepositFrozenEvent>
{
    public async Task Consume(ConsumeContext<DepositFrozenEvent> context)
    {
        var msg = context.Message;
        await sender.Send(
            new HandleDepositFrozenCommand(
                msg.LotId,
                msg.BidId,
                msg.UserId,
                msg.Role,
                msg.Amount,
                msg.HoldId,
                msg.FrozenAtUtc),
            context.CancellationToken);
    }
}

public sealed class DepositFreezeFailedConsumer(ISender sender) : IConsumer<DepositFreezeFailedEvent>
{
    public async Task Consume(ConsumeContext<DepositFreezeFailedEvent> context)
    {
        var msg = context.Message;
        await sender.Send(
            new HandleDepositFreezeFailedCommand(
                msg.LotId,
                msg.BidId,
                msg.UserId,
                msg.Role,
                msg.Amount,
                msg.ReasonCode,
                msg.Reason),
            context.CancellationToken);
    }
}

public sealed class GenerationUpsertedConsumer(AuctionsDbContext dbContext) : IConsumer<GenerationUpsertedEvent>
{
    public async Task Consume(ConsumeContext<GenerationUpsertedEvent> context)
    {
        var msg = context.Message;
        var existing = await dbContext.Generations.FirstOrDefaultAsync(g => g.Id == msg.GenerationId, context.CancellationToken);
        if (existing is null)
        {
            await dbContext.Generations.AddAsync(
                new GenerationReplica(
                    msg.GenerationId, msg.ModelId, msg.BrandId,
                    msg.GenerationName, msg.ModelName, msg.BrandName,
                    msg.StartYear, msg.EndYear),
                context.CancellationToken);
        }
        else
        {
            existing.Update(msg.ModelId, msg.BrandId, msg.GenerationName, msg.ModelName, msg.BrandName, msg.StartYear, msg.EndYear);
        }

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class GenerationDeletedConsumer(AuctionsDbContext dbContext) : IConsumer<GenerationDeletedEvent>
{
    public async Task Consume(ConsumeContext<GenerationDeletedEvent> context)
    {
        var replica = await dbContext.Generations.FirstOrDefaultAsync(g => g.Id == context.Message.GenerationId, context.CancellationToken);
        if (replica is null || replica.IsDeleted) return;
        replica.MarkDeleted();
        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class BrandUpsertedConsumer(AuctionsDbContext dbContext) : IConsumer<BrandUpsertedEvent>
{
    public async Task Consume(ConsumeContext<BrandUpsertedEvent> context)
    {
        var replicas = await dbContext.Generations.Where(g => g.BrandId == context.Message.BrandId).ToListAsync(context.CancellationToken);
        foreach (var r in replicas) r.UpdateBrandName(context.Message.Name);
        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class BrandDeletedConsumer(AuctionsDbContext dbContext) : IConsumer<BrandDeletedEvent>
{
    public async Task Consume(ConsumeContext<BrandDeletedEvent> context)
    {
        var replicas = await dbContext.Generations.Where(g => g.BrandId == context.Message.BrandId && !g.IsDeleted).ToListAsync(context.CancellationToken);
        foreach (var r in replicas) r.MarkDeleted();
        if (replicas.Count > 0) await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class ModelUpsertedConsumer(AuctionsDbContext dbContext) : IConsumer<ModelUpsertedEvent>
{
    public async Task Consume(ConsumeContext<ModelUpsertedEvent> context)
    {
        var replicas = await dbContext.Generations.Where(g => g.ModelId == context.Message.ModelId).ToListAsync(context.CancellationToken);
        foreach (var r in replicas) r.UpdateModelName(context.Message.Name);
        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class ModelDeletedConsumer(AuctionsDbContext dbContext) : IConsumer<ModelDeletedEvent>
{
    public async Task Consume(ConsumeContext<ModelDeletedEvent> context)
    {
        var replicas = await dbContext.Generations.Where(g => g.ModelId == context.Message.ModelId && !g.IsDeleted).ToListAsync(context.CancellationToken);
        foreach (var r in replicas) r.MarkDeleted();
        if (replicas.Count > 0) await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class CityUpsertedConsumer(AuctionsDbContext dbContext) : IConsumer<CityUpsertedEvent>
{
    public async Task Consume(ConsumeContext<CityUpsertedEvent> context)
    {
        var msg = context.Message;
        var existing = await dbContext.Cities.FirstOrDefaultAsync(c => c.Id == msg.CityId, context.CancellationToken);
        if (existing is null)
        {
            await dbContext.Cities.AddAsync(new CityReplica(msg.CityId, msg.RegionId, msg.CityName, msg.RegionName), context.CancellationToken);
        }
        else
        {
            existing.Update(msg.RegionId, msg.CityName, msg.RegionName);
        }

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class CityDeletedConsumer(AuctionsDbContext dbContext) : IConsumer<CityDeletedEvent>
{
    public async Task Consume(ConsumeContext<CityDeletedEvent> context)
    {
        var replica = await dbContext.Cities.FirstOrDefaultAsync(c => c.Id == context.Message.CityId, context.CancellationToken);
        if (replica is null || replica.IsDeleted) return;
        replica.MarkDeleted();
        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class RegionUpsertedConsumer(AuctionsDbContext dbContext) : IConsumer<RegionUpsertedEvent>
{
    public async Task Consume(ConsumeContext<RegionUpsertedEvent> context)
    {
        var replicas = await dbContext.Cities.Where(c => c.RegionId == context.Message.RegionId).ToListAsync(context.CancellationToken);
        foreach (var r in replicas) r.UpdateRegionName(context.Message.Name);
        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class RegionDeletedConsumer(AuctionsDbContext dbContext) : IConsumer<RegionDeletedEvent>
{
    public async Task Consume(ConsumeContext<RegionDeletedEvent> context)
    {
        var replicas = await dbContext.Cities.Where(c => c.RegionId == context.Message.RegionId && !c.IsDeleted).ToListAsync(context.CancellationToken);
        foreach (var r in replicas) r.MarkDeleted();
        if (replicas.Count > 0) await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class UserRegisteredConsumer(AuctionsDbContext dbContext) : IConsumer<UserRegisteredEvent>
{
    public async Task Consume(ConsumeContext<UserRegisteredEvent> context)
    {
        var msg = context.Message;
        var existing = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == msg.UserId, context.CancellationToken);
        if (existing is null)
        {
            await dbContext.Users.AddAsync(new UserReplica(msg.UserId, msg.Name, msg.Surname, msg.PhoneNumber), context.CancellationToken);
            await dbContext.SaveChangesAsync(context.CancellationToken);
        }
        else if (existing.UpdatedAtUtc is null)
        {
            existing.UpdateProfile(msg.Name, msg.Surname, msg.PhoneNumber);
            await dbContext.SaveChangesAsync(context.CancellationToken);
        }
    }
}

public sealed class UserProfileUpdatedConsumer(AuctionsDbContext dbContext) : IConsumer<UserProfileUpdatedEvent>
{
    public async Task Consume(ConsumeContext<UserProfileUpdatedEvent> context)
    {
        var msg = context.Message;
        var existing = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == msg.UserId, context.CancellationToken);
        if (existing is null)
        {
            await dbContext.Users.AddAsync(
                new UserReplica(msg.UserId, msg.Name, msg.Surname, msg.PhoneNumber, msg.OccurredAtUtc),
                context.CancellationToken);
            await dbContext.SaveChangesAsync(context.CancellationToken);
        }
        else if (existing.UpdateProfile(msg.Name, msg.Surname, msg.PhoneNumber, msg.OccurredAtUtc))
        {
            await dbContext.SaveChangesAsync(context.CancellationToken);
        }
    }
}
