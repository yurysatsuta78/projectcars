using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using FluentValidation;
using Identity.Application.Abstractions;
using Identity.Application.DTOs;
using Identity.Domain.Errors;
using Identity.Domain.Repositories;

namespace Identity.Application.Features.Users;

public sealed record GetCurrentUserQuery(Guid UserId) : IQuery<UserProfileDto>;

public sealed class GetCurrentUserQueryHandler(IUserRepository userRepository)
    : IQueryHandler<GetCurrentUserQuery, UserProfileDto>
{
    public async Task<Result<UserProfileDto>> Handle(
        GetCurrentUserQuery request,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            return IdentityErrors.UserNotFound;
        }

        return new UserProfileDto(
            user.Id,
            user.Name,
            user.Surname,
            user.PhoneNumber,
            user.Roles.Select(r => r.Name).ToArray());
    }
}

public sealed record UpdateProfileCommand(
    Guid UserId,
    string Name,
    string Surname,
    string PhoneNumber) : ICommand<UserProfileDto>;

public sealed class UpdateProfileCommandValidator : AbstractValidator<UpdateProfileCommand>
{
    public UpdateProfileCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Surname).NotEmpty().MaximumLength(50);
        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .MaximumLength(20)
            .Matches(@"^\+?[0-9]{9,15}$");
    }
}

public sealed class UpdateProfileCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IEventPublisher eventPublisher)
    : ICommandHandler<UpdateProfileCommand, UserProfileDto>
{
    public async Task<Result<UserProfileDto>> Handle(
        UpdateProfileCommand request,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            return IdentityErrors.UserNotFound;
        }

        var normalizedPhone = request.PhoneNumber.Trim();
        if (await userRepository.ExistsByPhoneNumberAsync(normalizedPhone, excludeUserId: user.Id, cancellationToken))
        {
            return IdentityErrors.PhoneAlreadyExists;
        }

        user.UpdateProfile(request.Name, request.Surname, normalizedPhone);
        await eventPublisher.PublishAsync(
            new UserProfileUpdatedEvent(user.Id, user.Name, user.Surname, user.PhoneNumber, DateTime.UtcNow),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new UserProfileDto(
            user.Id,
            user.Name,
            user.Surname,
            user.PhoneNumber,
            user.Roles.Select(r => r.Name).ToArray());
    }
}

public sealed record ChangePasswordCommand(
    Guid UserId,
    string CurrentPassword,
    string NewPassword) : ICommand;

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(6).MaximumLength(100);
    }
}

public sealed class ChangePasswordCommandHandler(
    IUserRepository userRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ChangePasswordCommand>
{
    public async Task<Result> Handle(
        ChangePasswordCommand request,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            return IdentityErrors.UserNotFound;
        }

        if (!passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            return IdentityErrors.InvalidCurrentPassword;
        }

        user.ChangePassword(passwordHasher.Hash(request.NewPassword));
        await refreshTokenRepository.RevokeAllForUserAsync(user.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
