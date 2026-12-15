using FluentAssertions;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace MicroMob.Tests;

public class AuthServiceTests
{
    private static Address SampleAddress()
        => Address.Create("Av. Paulista", "1000", "Bela Vista", "São Paulo", "SP", "01310100");

    private static User NewUser(UserRole role = UserRole.Operator)
        => new("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create("52998224725"), SampleAddress(), role, "$2a$11$hashed");

    [Fact]
    public async Task LoginAsync_ReturnsTokenWhenCredentialsAreValid()
    {
        var user = NewUser();
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var tokenGenerator = Substitute.For<ITokenGenerator>();

        repository.GetByEmailAsync(Email.Create("maria@micromob.com")).Returns(user);
        hasher.Verify("Password123", user.PasswordHash).Returns(true);
        tokenGenerator.GenerateToken(user).Returns("jwt-token-value");

        var service = new AuthService(repository, hasher, tokenGenerator, NullLogger<AuthService>.Instance);

        var response = await service.LoginAsync(new LoginRequest("  MARIA@micromob.com ", "Password123"));

        response.AccessToken.Should().Be("jwt-token-value");
        response.FullName.Should().Be("Maria Silva");
        response.Email.Should().Be("maria@micromob.com");
        response.Role.Should().Be(UserRole.Operator);
    }

    [Fact]
    public async Task LoginAsync_ThrowsUnauthorizedWhenUserDoesNotExistOrPasswordDoesNotMatch()
    {
        var user = NewUser();
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var tokenGenerator = Substitute.For<ITokenGenerator>();

        repository.GetByEmailAsync(Email.Create("missing@micromob.com")).Returns((User?)null);
        repository.GetByEmailAsync(Email.Create("maria@micromob.com")).Returns(user);
        hasher.Verify("WrongPass", user.PasswordHash).Returns(false);

        var service = new AuthService(repository, hasher, tokenGenerator, NullLogger<AuthService>.Instance);

        await FluentActions.Invoking(() => service.LoginAsync(new LoginRequest("missing@micromob.com", "Password123")))
            .Should().ThrowAsync<UnauthorizedException>();
        await FluentActions.Invoking(() => service.LoginAsync(new LoginRequest("maria@micromob.com", "WrongPass")))
            .Should().ThrowAsync<UnauthorizedException>();

        tokenGenerator.DidNotReceive().GenerateToken(Arg.Any<User>());
    }

    [Theory]
    [InlineData("", "Password123")]
    [InlineData("invalid-email", "Password123")]
    [InlineData("maria@micromob.com", "")]
    public async Task LoginAsync_ThrowsUnauthorizedForInvalidInputs(string email, string password)
    {
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var tokenGenerator = Substitute.For<ITokenGenerator>();
        var service = new AuthService(repository, hasher, tokenGenerator, NullLogger<AuthService>.Instance);

        await FluentActions.Invoking(() => service.LoginAsync(new LoginRequest(email, password)))
            .Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task LoginAsync_ThrowsForbiddenWhenUserIsInactive()
    {
        var user = NewUser();
        user.ChangeStatus(UserStatus.Inactive);
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var tokenGenerator = Substitute.For<ITokenGenerator>();

        repository.GetByEmailAsync(Email.Create("maria@micromob.com")).Returns(user);
        hasher.Verify("Password123", user.PasswordHash).Returns(true);

        var service = new AuthService(repository, hasher, tokenGenerator, NullLogger<AuthService>.Instance);

        await FluentActions.Invoking(() => service.LoginAsync(new LoginRequest("maria@micromob.com", "Password123")))
            .Should().ThrowAsync<ForbiddenException>();

        tokenGenerator.DidNotReceive().GenerateToken(Arg.Any<User>());
    }
}
