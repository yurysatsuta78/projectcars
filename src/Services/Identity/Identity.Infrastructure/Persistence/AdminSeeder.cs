using BuildingBlocks.Contracts.Events;
using Identity.Application.Abstractions;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Identity.Infrastructure.Persistence;

public static class AdminSeeder
{
    public static async Task SeedAdminAsync(
        IdentityDbContext dbContext,
        IPasswordHasher passwordHasher,
        IEventPublisher eventPublisher,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var phone = configuration["AdminSeed:PhoneNumber"];
        var password = configuration["AdminSeed:Password"];
        if (string.IsNullOrWhiteSpace(phone) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var normalizedPhone = phone.Trim();
        var exists = await dbContext.Users.AnyAsync(u => u.PhoneNumber == normalizedPhone, cancellationToken);
        if (exists)
        {
            return;
        }

        var name = configuration["AdminSeed:Name"] ?? "System";
        var surname = configuration["AdminSeed:Surname"] ?? "Admin";

        var admin = User.Create(name, surname, normalizedPhone, passwordHasher.Hash(password));
        var roles = await dbContext.Roles
            .Where(r => r.Id == (int)RoleType.Admin || r.Id == (int)RoleType.User)
            .ToListAsync(cancellationToken);

        foreach (var role in roles)
        {
            admin.AddRole(role);
        }

        await dbContext.Users.AddAsync(admin, cancellationToken);
        await eventPublisher.PublishAsync(
            new UserRegisteredEvent(admin.Id, admin.Name, admin.Surname, admin.PhoneNumber),
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded initial Admin account for phone {Phone}.", normalizedPhone);
    }
}
