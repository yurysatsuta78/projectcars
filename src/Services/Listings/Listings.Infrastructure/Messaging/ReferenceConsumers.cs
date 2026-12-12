using BuildingBlocks.Contracts.Events;
using Listings.Domain.Entities;
using Listings.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Listings.Infrastructure.Messaging;

public sealed class GenerationUpsertedConsumer(ListingsDbContext dbContext) : IConsumer<GenerationUpsertedEvent>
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

public sealed class GenerationDeletedConsumer(ListingsDbContext dbContext) : IConsumer<GenerationDeletedEvent>
{
    public async Task Consume(ConsumeContext<GenerationDeletedEvent> context)
    {
        var replica = await dbContext.Generations
            .FirstOrDefaultAsync(g => g.Id == context.Message.GenerationId, context.CancellationToken);
        if (replica is null) return;

        var hasCars = await dbContext.Cars.AnyAsync(c => c.GenerationId == replica.Id, context.CancellationToken);
        if (hasCars) replica.MarkDeleted();
        else dbContext.Generations.Remove(replica);

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class BrandUpsertedConsumer(ListingsDbContext dbContext) : IConsumer<BrandUpsertedEvent>
{
    public async Task Consume(ConsumeContext<BrandUpsertedEvent> context)
    {
        var msg = context.Message;
        var replicas = await dbContext.Generations
            .Where(g => g.BrandId == msg.BrandId)
            .ToListAsync(context.CancellationToken);

        foreach (var replica in replicas)
        {
            replica.UpdateBrandName(msg.Name);
        }

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class BrandDeletedConsumer(ListingsDbContext dbContext) : IConsumer<BrandDeletedEvent>
{
    public async Task Consume(ConsumeContext<BrandDeletedEvent> context)
    {
        var replicas = await dbContext.Generations
            .Where(g => g.BrandId == context.Message.BrandId)
            .ToListAsync(context.CancellationToken);

        foreach (var replica in replicas)
        {
            var hasCars = await dbContext.Cars.AnyAsync(c => c.GenerationId == replica.Id, context.CancellationToken);
            if (hasCars) replica.MarkDeleted();
            else dbContext.Generations.Remove(replica);
        }

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class ModelUpsertedConsumer(ListingsDbContext dbContext) : IConsumer<ModelUpsertedEvent>
{
    public async Task Consume(ConsumeContext<ModelUpsertedEvent> context)
    {
        var msg = context.Message;
        var replicas = await dbContext.Generations
            .Where(g => g.ModelId == msg.ModelId)
            .ToListAsync(context.CancellationToken);

        foreach (var replica in replicas)
        {
            replica.UpdateModelName(msg.Name);
        }

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class ModelDeletedConsumer(ListingsDbContext dbContext) : IConsumer<ModelDeletedEvent>
{
    public async Task Consume(ConsumeContext<ModelDeletedEvent> context)
    {
        var replicas = await dbContext.Generations
            .Where(g => g.ModelId == context.Message.ModelId)
            .ToListAsync(context.CancellationToken);

        foreach (var replica in replicas)
        {
            var hasCars = await dbContext.Cars.AnyAsync(c => c.GenerationId == replica.Id, context.CancellationToken);
            if (hasCars) replica.MarkDeleted();
            else dbContext.Generations.Remove(replica);
        }

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class CityUpsertedConsumer(ListingsDbContext dbContext) : IConsumer<CityUpsertedEvent>
{
    public async Task Consume(ConsumeContext<CityUpsertedEvent> context)
    {
        var msg = context.Message;
        var existing = await dbContext.Cities.FirstOrDefaultAsync(c => c.Id == msg.CityId, context.CancellationToken);

        if (existing is null)
        {
            await dbContext.Cities.AddAsync(
                new CityReplica(msg.CityId, msg.RegionId, msg.CityName, msg.RegionName),
                context.CancellationToken);
        }
        else
        {
            existing.Update(msg.RegionId, msg.CityName, msg.RegionName);
        }

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class CityDeletedConsumer(ListingsDbContext dbContext) : IConsumer<CityDeletedEvent>
{
    public async Task Consume(ConsumeContext<CityDeletedEvent> context)
    {
        var replica = await dbContext.Cities
            .FirstOrDefaultAsync(c => c.Id == context.Message.CityId, context.CancellationToken);
        if (replica is null) return;

        var hasCars = await dbContext.Cars.AnyAsync(c => c.CityId == replica.Id, context.CancellationToken);
        if (hasCars) replica.MarkDeleted();
        else dbContext.Cities.Remove(replica);

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class RegionUpsertedConsumer(ListingsDbContext dbContext) : IConsumer<RegionUpsertedEvent>
{
    public async Task Consume(ConsumeContext<RegionUpsertedEvent> context)
    {
        var msg = context.Message;
        var replicas = await dbContext.Cities
            .Where(c => c.RegionId == msg.RegionId)
            .ToListAsync(context.CancellationToken);

        foreach (var replica in replicas)
        {
            replica.UpdateRegionName(msg.Name);
        }

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class RegionDeletedConsumer(ListingsDbContext dbContext) : IConsumer<RegionDeletedEvent>
{
    public async Task Consume(ConsumeContext<RegionDeletedEvent> context)
    {
        var replicas = await dbContext.Cities
            .Where(c => c.RegionId == context.Message.RegionId)
            .ToListAsync(context.CancellationToken);

        foreach (var replica in replicas)
        {
            var hasCars = await dbContext.Cars.AnyAsync(c => c.CityId == replica.Id, context.CancellationToken);
            if (hasCars) replica.MarkDeleted();
            else dbContext.Cities.Remove(replica);
        }

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class UserRegisteredConsumer(ListingsDbContext dbContext) : IConsumer<UserRegisteredEvent>
{
    public async Task Consume(ConsumeContext<UserRegisteredEvent> context)
    {
        var msg = context.Message;
        var existing = await dbContext.Sellers.FirstOrDefaultAsync(s => s.Id == msg.UserId, context.CancellationToken);

        if (existing is null)
        {
            await dbContext.Sellers.AddAsync(
                new SellerReplica(msg.UserId, msg.Name, msg.Surname, msg.PhoneNumber),
                context.CancellationToken);
        }
        else
        {
            existing.Update(msg.Name, msg.Surname, msg.PhoneNumber);
        }

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}

public sealed class UserProfileUpdatedConsumer(ListingsDbContext dbContext) : IConsumer<UserProfileUpdatedEvent>
{
    public async Task Consume(ConsumeContext<UserProfileUpdatedEvent> context)
    {
        var msg = context.Message;
        var existing = await dbContext.Sellers.FirstOrDefaultAsync(s => s.Id == msg.UserId, context.CancellationToken);

        if (existing is null)
        {
            await dbContext.Sellers.AddAsync(
                new SellerReplica(msg.UserId, msg.Name, msg.Surname, msg.PhoneNumber),
                context.CancellationToken);
        }
        else
        {
            existing.Update(msg.Name, msg.Surname, msg.PhoneNumber);
        }

        await dbContext.SaveChangesAsync(context.CancellationToken);
    }
}
