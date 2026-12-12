using BuildingBlocks.Domain;

namespace Identity.Domain.Errors;

public static class IdentityErrors
{
    public static readonly Error UserNotFound =
        Error.NotFound("Identity.UserNotFound", "User was not found.");

    public static readonly Error PhoneAlreadyExists =
        Error.Conflict("Identity.PhoneAlreadyExists", "A user with this phone number already exists.");

    public static readonly Error InvalidCredentials =
        Error.Unauthorized("Identity.InvalidCredentials", "Invalid phone number or password.");

    public static readonly Error InvalidRefreshToken =
        Error.Unauthorized("Identity.InvalidRefreshToken", "Refresh token is invalid or expired.");

    public static readonly Error InvalidCurrentPassword =
        Error.Validation("Identity.InvalidCurrentPassword", "Current password is incorrect.");
}
