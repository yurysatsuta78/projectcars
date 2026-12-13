using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using FluentValidation;
using Identity.Application.Abstractions;
using Identity.Application.DTOs;
using Identity.Domain.Entities;
using Identity.Domain.Errors;
using Identity.Domain.Repositories;

namespace Identity.Application.Features.Auth;

public sealed record LoginCommand(
    string PhoneNumber,
    string Password) : ICommand<AuthResultDto>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class LoginCommandHandler(
    IUserRepository userRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IPasswordHasher passwordHasher,
    IJwtProvider jwtProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<LoginCommand, AuthResultDto>
{
    public async Task<Result<AuthResultDto>> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByPhoneNumberAsync(request.PhoneNumber.Trim(), cancellationToken);
        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return IdentityErrors.InvalidCredentials;
        }

        var accessToken = jwtProvider.GenerateAccessToken(user);
        var accessExpiry = jwtProvider.GetAccessTokenExpiryUtc();
        var refreshTokenValue = jwtProvider.GenerateRefreshToken();
        var refreshTokenHash = jwtProvider.HashRefreshToken(refreshTokenValue);
        var refreshExpiry = jwtProvider.GetRefreshTokenExpiryUtc();

        var refreshToken = RefreshToken.Create(user.Id, refreshTokenHash, refreshExpiry);
        await refreshTokenRepository.AddAsync(refreshToken, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var profile = new UserProfileDto(
            user.Id,
            user.Name,
            user.Surname,
            user.PhoneNumber,
            user.Roles.Select(r => r.Name).ToArray());

        return new AuthResultDto(profile, accessToken, accessExpiry, refreshTokenValue, refreshExpiry);
    }
}
