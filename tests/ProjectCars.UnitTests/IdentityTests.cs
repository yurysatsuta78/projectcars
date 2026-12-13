using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using Identity.Application.Abstractions;
using Identity.Application.Features.Auth;
using Identity.Application.Features.Users;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using Identity.Domain.Errors;
using Identity.Domain.Repositories;
using NSubstitute;
using Xunit;

namespace ProjectCars.UnitTests;

public sealed class IdentityTests
{
    [Theory]
    [InlineData("+375291234567", true)]
    [InlineData("invalid-phone", false)]
    [InlineData("123", false)]
    public void RegisterValidator_ValidatesPhoneNumber(string phone, bool expectedValid)
    {
        var validator = new RegisterCommandValidator();
        var result = validator.Validate(new RegisterCommand("Yury", "Test", phone, "Password123"));
        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public async Task RegisterHandler_ReturnsConflict_WhenPhoneExists()
    {
        var userRepo = Substitute.For<IUserRepository>();
        userRepo.ExistsByPhoneNumberAsync("+375291234567", null, Arg.Any<CancellationToken>()).Returns(true);

        var handler = new RegisterCommandHandler(
            userRepo,
            Substitute.For<IPasswordHasher>(),
            Substitute.For<IUnitOfWork>(),
            Substitute.For<IEventPublisher>());

        var result = await handler.Handle(new RegisterCommand("Yury", "Test", "+375291234567", "Password123"), default);

        Assert.True(result.IsFailure);
        Assert.Equal(IdentityErrors.PhoneAlreadyExists, result.Error);
    }

    [Fact]
    public async Task LoginHandler_ReturnsInvalidCredentials_WhenPasswordWrongOrUserMissing()
    {
        var userRepo = Substitute.For<IUserRepository>();
        userRepo.GetByPhoneNumberAsync("+375291234567", Arg.Any<CancellationToken>()).Returns((User?)null);

        var handler = new LoginCommandHandler(
            userRepo,
            Substitute.For<IRefreshTokenRepository>(),
            Substitute.For<IPasswordHasher>(),
            Substitute.For<IJwtProvider>(),
            Substitute.For<IUnitOfWork>());

        var missingResult = await handler.Handle(new LoginCommand("+375291234567", "Password123"), default);
        Assert.True(missingResult.IsFailure);
        Assert.Equal(IdentityErrors.InvalidCredentials, missingResult.Error);

        var user = User.Create("Yury", "Test", "+375291234567", "hashed-pw");
        userRepo.GetByPhoneNumberAsync("+375291234567", Arg.Any<CancellationToken>()).Returns(user);

        var wrongPwResult = await handler.Handle(new LoginCommand("+375291234567", "WrongPass"), default);
        Assert.True(wrongPwResult.IsFailure);
        Assert.Equal(IdentityErrors.InvalidCredentials, wrongPwResult.Error);
    }

    [Fact]
    public async Task LoginHandler_StoresHashedRefreshToken_NotRawToken()
    {
        var user = User.Create("Yury", "Test", "+375291234567", "hashed-pw");
        user.AddRole(new Role((int)RoleType.User, "User"));

        var userRepo = Substitute.For<IUserRepository>();
        userRepo.GetByPhoneNumberAsync("+375291234567", Arg.Any<CancellationToken>()).Returns(user);

        var refreshRepo = Substitute.For<IRefreshTokenRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.Verify("Password123", "hashed-pw").Returns(true);

        var jwt = Substitute.For<IJwtProvider>();
        jwt.GenerateAccessToken(user).Returns("jwt-access");
        jwt.GetAccessTokenExpiryUtc().Returns(DateTime.UtcNow.AddMinutes(30));
        jwt.GenerateRefreshToken().Returns("raw-refresh-token");
        jwt.HashRefreshToken("raw-refresh-token").Returns("sha256-hashed-refresh");
        jwt.GetRefreshTokenExpiryUtc().Returns(DateTime.UtcNow.AddDays(7));

        var uow = Substitute.For<IUnitOfWork>();

        var handler = new LoginCommandHandler(userRepo, refreshRepo, hasher, jwt, uow);
        var result = await handler.Handle(new LoginCommand("+375291234567", "Password123"), default);

        Assert.True(result.IsSuccess);
        Assert.Equal("raw-refresh-token", result.Value.RefreshToken);
        await refreshRepo.Received(1).AddAsync(
            Arg.Is<RefreshToken>(t => t.Token == "sha256-hashed-refresh"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegisterHandler_PublishesEventBeforeSaveChanges_ForOutboxAtomicity()
    {
        var callOrder = new List<string>();
        var userRepo = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.Hash(Arg.Any<string>()).Returns("hashed");

        var uow = Substitute.For<IUnitOfWork>();
        uow.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1)
            .AndDoes(_ => callOrder.Add("SaveChanges"));

        var publisher = Substitute.For<IEventPublisher>();
        publisher.PublishAsync(Arg.Any<UserRegisteredEvent>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask)
            .AndDoes(_ => callOrder.Add("Publish"));

        var handler = new RegisterCommandHandler(userRepo, hasher, uow, publisher);
        var result = await handler.Handle(new RegisterCommand("Yury", "Test", "+375291234567", "Password123"), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(["Publish", "SaveChanges"], callOrder);
    }

    [Fact]
    public async Task RefreshSessionHandler_RotatesActiveToken_AndRejectsExpiredOrRevoked()
    {
        var user = User.Create("Yury", "Test", "+375291234567", "hash");
        user.AddRole(new Role((int)RoleType.User, "User"));

        var activeToken = RefreshToken.Create(user.Id, "old-hash", DateTime.UtcNow.AddDays(1));
        var expiredToken = RefreshToken.Create(user.Id, "expired-hash", DateTime.UtcNow.AddMinutes(-5));

        var refreshRepo = Substitute.For<IRefreshTokenRepository>();
        refreshRepo.GetByTokenAsync("old-hash", Arg.Any<CancellationToken>()).Returns(activeToken);
        refreshRepo.GetByTokenAsync("expired-hash", Arg.Any<CancellationToken>()).Returns(expiredToken);
        refreshRepo.TryRevokeActiveAsync(activeToken.Id, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(true, false);

        var userRepo = Substitute.For<IUserRepository>();
        userRepo.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var jwt = Substitute.For<IJwtProvider>();
        jwt.HashRefreshToken("old-raw").Returns("old-hash");
        jwt.HashRefreshToken("expired-raw").Returns("expired-hash");
        jwt.HashRefreshToken("unknown-raw").Returns("unknown-hash");
        jwt.GenerateAccessToken(user).Returns("new-access");
        jwt.GetAccessTokenExpiryUtc().Returns(DateTime.UtcNow.AddMinutes(30));
        jwt.GenerateRefreshToken().Returns("new-raw");
        jwt.HashRefreshToken("new-raw").Returns("new-hash");
        jwt.GetRefreshTokenExpiryUtc().Returns(DateTime.UtcNow.AddDays(7));

        var uow = Substitute.For<IUnitOfWork>();
        var handler = new RefreshSessionCommandHandler(refreshRepo, userRepo, jwt, uow);

        var expiredResult = await handler.Handle(new RefreshSessionCommand("expired-raw"), default);
        Assert.True(expiredResult.IsFailure);
        Assert.Equal(IdentityErrors.InvalidRefreshToken, expiredResult.Error);

        var unknownResult = await handler.Handle(new RefreshSessionCommand("unknown-raw"), default);
        Assert.True(unknownResult.IsFailure);
        Assert.Equal(IdentityErrors.InvalidRefreshToken, unknownResult.Error);

        var emptyResult = await handler.Handle(new RefreshSessionCommand(""), default);
        Assert.True(emptyResult.IsFailure);
        Assert.Equal(IdentityErrors.InvalidRefreshToken, emptyResult.Error);
        Assert.Equal(ErrorType.Unauthorized, emptyResult.Error.Type);

        var okResult = await handler.Handle(new RefreshSessionCommand("old-raw"), default);
        Assert.True(okResult.IsSuccess);
        Assert.Equal("new-raw", okResult.Value.RefreshToken);
        await refreshRepo.Received(1).AddAsync(Arg.Is<RefreshToken>(t => t.Token == "new-hash"), Arg.Any<CancellationToken>());
        await uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

        // Concurrent replay fails when atomic TryRevokeActiveAsync returns false
        var raceReplay = await handler.Handle(new RefreshSessionCommand("old-raw"), default);
        Assert.True(raceReplay.IsFailure);
        Assert.Equal(IdentityErrors.InvalidRefreshToken, raceReplay.Error);

        // Within 10s grace window (multi-tab retry): returns 401 WITHOUT revoking all user sessions
        var justRevoked = RefreshToken.Create(user.Id, "grace-hash", DateTime.UtcNow.AddDays(5));
        justRevoked.Revoke();
        refreshRepo.GetByTokenAsync("grace-hash", Arg.Any<CancellationToken>()).Returns(justRevoked);
        jwt.HashRefreshToken("grace-raw").Returns("grace-hash");

        var graceResult = await handler.Handle(new RefreshSessionCommand("grace-raw"), default);
        Assert.True(graceResult.IsFailure);
        Assert.Equal(IdentityErrors.InvalidRefreshToken, graceResult.Error);
        await refreshRepo.DidNotReceive().RevokeAllForUserAsync(user.Id, Arg.Any<CancellationToken>());

        // Outside 10s grace window (real replay): revokes ALL user sessions
        var oldRevoked = RefreshToken.Create(user.Id, "reused-hash", DateTime.UtcNow.AddDays(5));
        typeof(RefreshToken).GetProperty(nameof(RefreshToken.RevokedAtUtc))!
            .SetValue(oldRevoked, DateTime.UtcNow.AddSeconds(-30));
        refreshRepo.GetByTokenAsync("reused-hash", Arg.Any<CancellationToken>()).Returns(oldRevoked);
        jwt.HashRefreshToken("reused-raw").Returns("reused-hash");

        var reuseResult = await handler.Handle(new RefreshSessionCommand("reused-raw"), default);
        Assert.True(reuseResult.IsFailure);
        Assert.Equal(IdentityErrors.InvalidRefreshToken, reuseResult.Error);
        await refreshRepo.Received(1).RevokeAllForUserAsync(user.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LogoutHandler_RevokesActiveToken_AndSucceedsSilentlyWhenMissing()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), "hashed-cookie", DateTime.UtcNow.AddDays(1));
        var refreshRepo = Substitute.For<IRefreshTokenRepository>();
        refreshRepo.GetByTokenAsync("hashed-cookie", Arg.Any<CancellationToken>()).Returns(token);

        var jwt = Substitute.For<IJwtProvider>();
        jwt.HashRefreshToken("raw-cookie").Returns("hashed-cookie");
        var uow = Substitute.For<IUnitOfWork>();

        var handler = new LogoutCommandHandler(refreshRepo, jwt, uow);

        var nullResult = await handler.Handle(new LogoutCommand(null), default);
        Assert.True(nullResult.IsSuccess);
        await uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

        var okResult = await handler.Handle(new LogoutCommand("raw-cookie"), default);
        Assert.True(okResult.IsSuccess);
        Assert.False(token.IsActive);
        await uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangePasswordHandler_RejectsWrongCurrentPassword_AndRevokesAllTokensOnSuccess()
    {
        var user = User.Create("Yury", "Test", "+375291234567", "old-hash");
        var userRepo = Substitute.For<IUserRepository>();
        userRepo.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var refreshRepo = Substitute.For<IRefreshTokenRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.Verify("correct", "old-hash").Returns(true);
        hasher.Hash("NewPass123").Returns("new-hash");
        var uow = Substitute.For<IUnitOfWork>();

        var handler = new ChangePasswordCommandHandler(userRepo, refreshRepo, hasher, uow);

        var wrongResult = await handler.Handle(new ChangePasswordCommand(user.Id, "wrong", "NewPass123"), default);
        Assert.True(wrongResult.IsFailure);
        Assert.Equal(IdentityErrors.InvalidCurrentPassword, wrongResult.Error);
        await refreshRepo.DidNotReceive().RevokeAllForUserAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

        var okResult = await handler.Handle(new ChangePasswordCommand(user.Id, "correct", "NewPass123"), default);
        Assert.True(okResult.IsSuccess);
        Assert.Equal("new-hash", user.PasswordHash);
        await refreshRepo.Received(1).RevokeAllForUserAsync(user.Id, Arg.Any<CancellationToken>());
        await uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateProfileHandler_RejectsDuplicatePhone_AndPublishesEventBeforeSave()
    {
        var user = User.Create("Yury", "Test", "+375291111111", "hash");
        var userRepo = Substitute.For<IUserRepository>();
        userRepo.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        userRepo.ExistsByPhoneNumberAsync("+375299999999", user.Id, Arg.Any<CancellationToken>()).Returns(true);

        var callOrder = new List<string>();
        var uow = Substitute.For<IUnitOfWork>();
        uow.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(1)
            .AndDoes(_ => callOrder.Add("SaveChanges"));

        var publisher = Substitute.For<IEventPublisher>();
        publisher.PublishAsync(Arg.Any<UserProfileUpdatedEvent>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask)
            .AndDoes(_ => callOrder.Add("Publish"));

        var handler = new UpdateProfileCommandHandler(userRepo, uow, publisher);

        var conflict = await handler.Handle(new UpdateProfileCommand(user.Id, "New", "Name", "+375299999999"), default);
        Assert.True(conflict.IsFailure);
        Assert.Equal(IdentityErrors.PhoneAlreadyExists, conflict.Error);

        var ok = await handler.Handle(new UpdateProfileCommand(user.Id, "New", "Name", "+375292222222"), default);
        Assert.True(ok.IsSuccess);
        Assert.Equal(["Publish", "SaveChanges"], callOrder);
        Assert.Equal("+375292222222", ok.Value.PhoneNumber);
    }

    [Fact]
    public async Task UpdateUserRolesHandler_BlocksAdminSelfDemotion_AndRevokesTargetTokensOnSuccess()
    {
        var admin = User.Create("Admin", "One", "+375291000001", "hash");
        var target = User.Create("User", "Two", "+375291000002", "hash");
        var adminRole = new Role((int)RoleType.Admin, "Admin");
        var userRole = new Role((int)RoleType.User, "User");
        admin.AddRole(adminRole);
        target.AddRole(userRole);

        var userRepo = Substitute.For<IUserRepository>();
        userRepo.GetByIdAsync(admin.Id, Arg.Any<CancellationToken>()).Returns(admin);
        userRepo.GetByIdAsync(target.Id, Arg.Any<CancellationToken>()).Returns(target);
        userRepo.GetRolesAsync(Arg.Any<IEnumerable<RoleType>>(), Arg.Any<CancellationToken>())
            .Returns([userRole, adminRole]);

        var refreshRepo = Substitute.For<IRefreshTokenRepository>();
        var uow = Substitute.For<IUnitOfWork>();

        var handler = new UpdateUserRolesCommandHandler(userRepo, refreshRepo, uow);

        // Self-demotion blocked
        var selfDemote = await handler.Handle(
            new UpdateUserRolesCommand(admin.Id, admin.Id, [RoleType.User]), default);
        Assert.True(selfDemote.IsFailure);
        Assert.Equal(IdentityErrors.CannotDemoteSelf, selfDemote.Error);

        // Promoting another user succeeds and revokes their refresh tokens
        var promote = await handler.Handle(
            new UpdateUserRolesCommand(target.Id, admin.Id, [RoleType.User, RoleType.Admin]), default);
        Assert.True(promote.IsSuccess);
        Assert.Contains("Admin", promote.Value.Roles);
        await refreshRepo.Received(1).RevokeAllForUserAsync(target.Id, Arg.Any<CancellationToken>());
        await uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
