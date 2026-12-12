using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using FluentValidation;
using Identity.Application.Abstractions;
using Identity.Application.DTOs;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using Identity.Domain.Errors;
using Identity.Domain.Repositories;

namespace Identity.Application.Features.Auth;

public sealed record RegisterCommand(
    string Name,
    string Surname,
    string PhoneNumber,
    string Password) : ICommand<UserProfileDto>;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Surname).NotEmpty().MaximumLength(50);
        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .MaximumLength(20)
            .Matches(@"^\+?[0-9]{9,15}$")
            .WithMessage("Phone number must contain 9 to 15 digits and may start with '+'.");
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6).MaximumLength(100);
    }
}

public sealed class RegisterCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    IEventPublisher eventPublisher)
    : ICommandHandler<RegisterCommand, UserProfileDto>
{
    public async Task<Result<UserProfileDto>> Handle(
        RegisterCommand request,
        CancellationToken cancellationToken)
    {
        var normalizedPhone = request.PhoneNumber.Trim();
        if (await userRepository.ExistsByPhoneNumberAsync(normalizedPhone, cancellationToken: cancellationToken))
        {
            return IdentityErrors.PhoneAlreadyExists;
        }

        var passwordHash = passwordHasher.Hash(request.Password);
        var user = User.Create(request.Name, request.Surname, normalizedPhone, passwordHash);

        var defaultRole = await userRepository.GetRoleAsync(RoleType.User, cancellationToken);
        if (defaultRole is not null)
        {
            user.AddRole(defaultRole);
        }

        await userRepository.AddAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await eventPublisher.PublishAsync(
            new UserRegisteredEvent(user.Id, user.Name, user.Surname, user.PhoneNumber),
            cancellationToken);

        return new UserProfileDto(
            user.Id,
            user.Name,
            user.Surname,
            user.PhoneNumber,
            user.Roles.Select(r => r.Name).ToArray());
    }
}
