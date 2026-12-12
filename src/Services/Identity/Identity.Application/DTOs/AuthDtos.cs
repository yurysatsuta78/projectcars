namespace Identity.Application.DTOs;

public sealed record UserProfileDto(
    Guid Id,
    string Name,
    string Surname,
    string PhoneNumber,
    IReadOnlyList<string> Roles);

public sealed record AuthResultDto(
    UserProfileDto User,
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc);
