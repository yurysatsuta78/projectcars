using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using FluentValidation;
using Identity.Application.Abstractions;
using Identity.Application.DTOs;
using Identity.Domain.Entities;
using Identity.Domain.Errors;
using Identity.Domain.Repositories;

namespace Identity.Application.Features.Auth;

public sealed record RefreshSessionCommand(string RefreshToken) : ICommand<AuthResultDto>;

public sealed class RefreshSessionCommandValidator : AbstractValidator<RefreshSessionCommand>
{
    public RefreshSessionCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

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
        var existingToken = await refreshTokenRepository.GetByTokenAsync(request.RefreshToken, cancellationToken);
        if (existingToken is null || !existingToken.IsActive)
        {
            return IdentityErrors.InvalidRefreshToken;
        }

        var user = await userRepository.GetByIdAsync(existingToken.UserId, cancellationToken);
        if (user is null)
        {
            return IdentityErrors.UserNotFound;
        }

        existingToken.Revoke();

        var newAccessToken = jwtProvider.GenerateAccessToken(user);
        var newRefreshTokenValue = jwtProvider.GenerateRefreshToken();
        var newRefreshExpiry = jwtProvider.GetRefreshTokenExpiryUtc();

        await refreshTokenRepository.AddAsync(
            RefreshToken.Create(user.Id, newRefreshTokenValue, newRefreshExpiry),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var profile = new UserProfileDto(
            user.Id,
            user.Name,
            user.Surname,
            user.PhoneNumber,
            user.Roles.Select(r => r.Name).ToArray());

        return new AuthResultDto(profile, newAccessToken, newRefreshTokenValue, newRefreshExpiry);
    }
}

public sealed record LogoutCommand(string? RefreshToken) : ICommand;

public sealed class LogoutCommandHandler(
    IRefreshTokenRepository refreshTokenRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<LogoutCommand>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var token = await refreshTokenRepository.GetByTokenAsync(request.RefreshToken, cancellationToken);
            if (token is not null && token.IsActive)
            {
                token.Revoke();
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        return Result.Success();
    }
}
