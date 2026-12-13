using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Domain;
using FluentValidation;
using Identity.Application.DTOs;
using Identity.Domain.Enums;
using Identity.Domain.Errors;
using Identity.Domain.Repositories;

namespace Identity.Application.Features.Users;

public sealed record GetUsersAdminQuery(int Page = 1, int PageSize = 20) : IQuery<PagedResult<UserProfileDto>>;

public sealed class GetUsersAdminQueryHandler(IUserRepository userRepository)
    : IQueryHandler<GetUsersAdminQuery, PagedResult<UserProfileDto>>
{
    public async Task<Result<PagedResult<UserProfileDto>>> Handle(
        GetUsersAdminQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (items, totalCount) = await userRepository.GetPagedAsync(page, pageSize, cancellationToken);
        var dtos = items.Select(u => new UserProfileDto(
            u.Id,
            u.Name,
            u.Surname,
            u.PhoneNumber,
            u.Roles.Select(r => r.Name).ToArray())).ToArray();

        return new PagedResult<UserProfileDto>(dtos, totalCount, page, pageSize);
    }
}

public sealed record UpdateUserRolesCommand(
    Guid TargetUserId,
    Guid ActorUserId,
    IReadOnlyList<RoleType> Roles) : ICommand<UserProfileDto>;

public sealed class UpdateUserRolesCommandValidator : AbstractValidator<UpdateUserRolesCommand>
{
    public UpdateUserRolesCommandValidator()
    {
        RuleFor(x => x.TargetUserId).NotEmpty();
        RuleFor(x => x.Roles).NotEmpty().WithMessage("At least one role must be specified.");
        RuleForEach(x => x.Roles).IsInEnum();
    }
}

public sealed class UpdateUserRolesCommandHandler(
    IUserRepository userRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateUserRolesCommand, UserProfileDto>
{
    public async Task<Result<UserProfileDto>> Handle(
        UpdateUserRolesCommand request,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.TargetUserId, cancellationToken);
        if (user is null)
        {
            return IdentityErrors.UserNotFound;
        }

        if (request.TargetUserId == request.ActorUserId && !request.Roles.Contains(RoleType.Admin))
        {
            return IdentityErrors.CannotDemoteSelf;
        }

        var roleEntities = await userRepository.GetRolesAsync(request.Roles, cancellationToken);
        if (roleEntities.Count == 0)
        {
            return IdentityErrors.InvalidRoles;
        }

        user.SetRoles(roleEntities);
        await refreshTokenRepository.RevokeAllForUserAsync(user.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new UserProfileDto(
            user.Id,
            user.Name,
            user.Surname,
            user.PhoneNumber,
            user.Roles.Select(r => r.Name).ToArray());
    }
}
