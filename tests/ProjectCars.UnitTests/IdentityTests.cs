using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using Identity.Application.Abstractions;
using Identity.Application.Features.Auth;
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
}
