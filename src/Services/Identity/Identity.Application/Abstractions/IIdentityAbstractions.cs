using Identity.Domain.Entities;

namespace Identity.Application.Abstractions;

public interface IJwtProvider
{
    string GenerateAccessToken(User user);
    DateTime GetAccessTokenExpiryUtc();
    string GenerateRefreshToken();
    string HashRefreshToken(string rawToken);
    DateTime GetRefreshTokenExpiryUtc();
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent message, CancellationToken cancellationToken = default)
        where TEvent : class;
}
