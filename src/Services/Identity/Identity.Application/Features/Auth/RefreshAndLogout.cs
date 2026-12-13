using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using Identity.Application.Abstractions;
using Identity.Application.DTOs;
using Identity.Domain.Entities;
using Identity.Domain.Errors;
using Identity.Domain.Repositories;

namespace Identity.Application.Features.Auth;

public sealed record RefreshSessionCommand(string RefreshToken) : ICommand<AuthResultDto>;

public sealed class RefreshSessionCommandHandler(
    IRefreshTokenRepository refreshTokenRepository,
    IUserRepository userRepository,
    IJwtProvider jwtProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RefreshSessionCommand, AuthResultDto>
{
    public async Task<Result<AuthResultDto>> Handle(
        RefreshSessionCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return IdentityErrors.InvalidRefreshToken;
        }

        var tokenHash = jwtProvider.HashRefreshToken(request.RefreshToken);
        var existingToken = await refreshTokenRepository.GetByTokenAsync(tokenHash, cancellationToken);
        if (existingToken is null)
        {
            return IdentityErrors.InvalidRefreshToken;
        }

        if (!existingToken.IsActive)
        {
            // Reuse detection: an already-revoked but unexpired token indicates possible session theft.
            if (existingToken.RevokedAtUtc is not null && existingToken.ExpiresAtUtc > DateTime.UtcNow)
            {
                await refreshTokenRepository.RevokeAllForUserAsync(existingToken.UserId, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return IdentityErrors.InvalidRefreshToken;
        }

        var user = await userRepository.GetByIdAsync(existingToken.UserId, cancellationToken);
        if (user is null)
        {
            return IdentityErrors.UserNotFound;
        }

        // Atomic single-use token claim prevents concurrent refresh replay races
        var revoked = await refreshTokenRepository.TryRevokeActiveAsync(existingToken.Id, DateTime.UtcNow, cancellationToken);
        if (!revoked)
        {
            return IdentityErrors.InvalidRefreshToken;
        }

        var newAccessToken = jwtProvider.GenerateAccessToken(user);
        var newAccessExpiry = jwtProvider.GetAccessTokenExpiryUtc();
        var newRefreshTokenValue = jwtProvider.GenerateRefreshToken();
        var newRefreshTokenHash = jwtProvider.HashRefreshToken(newRefreshTokenValue);
        var newRefreshExpiry = jwtProvider.GetRefreshTokenExpiryUtc();

        await refreshTokenRepository.AddAsync(
            RefreshToken.Create(user.Id, newRefreshTokenHash, newRefreshExpiry),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var profile = new UserProfileDto(
            user.Id,
            user.Name,
            user.Surname,
            user.PhoneNumber,
            user.Roles.Select(r => r.Name).ToArray());

        return new AuthResultDto(profile, newAccessToken, newAccessExpiry, newRefreshTokenValue, newRefreshExpiry);
    }
}

public sealed record LogoutCommand(string? RefreshToken) : ICommand;

public sealed class LogoutCommandHandler(
    IRefreshTokenRepository refreshTokenRepository,
    IJwtProvider jwtProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<LogoutCommand>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var tokenHash = jwtProvider.HashRefreshToken(request.RefreshToken);
            var token = await refreshTokenRepository.GetByTokenAsync(tokenHash, cancellationToken);
            if (token is not null && token.IsActive)
            {
                token.Revoke();
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        return Result.Success();
    }
}
