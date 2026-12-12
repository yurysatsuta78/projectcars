using BuildingBlocks.Domain;

namespace Identity.Domain.Entities;

public sealed class RefreshToken : Entity
{
    private RefreshToken()
    {
    }

    private RefreshToken(Guid id, Guid userId, string token, DateTime expiresAtUtc)
        : base(id)
    {
        UserId = userId;
        Token = token;
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public Guid UserId { get; private set; }
    public string Token { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }

    public bool IsActive => RevokedAtUtc is null && DateTime.UtcNow < ExpiresAtUtc;

    public static RefreshToken Create(Guid userId, string token, DateTime expiresAtUtc) =>
        new(Guid.NewGuid(), userId, token, expiresAtUtc);

    public void Revoke()
    {
        if (RevokedAtUtc is null)
        {
            RevokedAtUtc = DateTime.UtcNow;
        }
    }
}
