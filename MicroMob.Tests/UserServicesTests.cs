using FluentAssertions;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace MicroMob.Tests;

public class UserServicesTests
{
    private const string ValidCpf1 = "52998224725";
    private const string ValidCpf1Formatted = "529.982.247-25";
    private const string ValidCpf2 = "11144477735";

    private static Address SampleAddress(string? complement = "Apto 42")
        => Address.Create("Av. Paulista", "1000", "Bela Vista", "São Paulo", "SP", "01310100", complement);

    private static AddressRequest SampleAddressRequest(string? complement = "Apto 42")
        => new("Av. Paulista", "1000", "Bela Vista", "São Paulo", "SP", "01310100", complement);

    [Fact]
    public async Task CreateUserService_CreatesValidUserAndReturnsFullDetailsWithMaskedCpf()
    {
        var repository = Substitute.For<IUserRepository>();
        var service = new CreateUserService(repository, NullLogger<CreateUserService>.Instance);

        var response = await service.ExecuteAsync(new CreateUserRequest(
            "  Maria Silva  ",
            "  Maria.Silva@MicroMob.COM ",
            ValidCpf1,
            SampleAddressRequest(),
            UserRole.Customer));

        response.FullName.Should().Be("Maria Silva");
        response.Email.Should().Be("maria.silva@micromob.com");
        response.Cpf.Should().Be("***.982.247-**");
        response.Address.Street.Should().Be("Av. Paulista");
        response.Address.Number.Should().Be("1000");
        response.Address.Neighborhood.Should().Be("Bela Vista");
        response.Address.City.Should().Be("São Paulo");
        response.Address.State.Should().Be("SP");
        response.Address.ZipCode.Should().Be("01310100");
        response.Address.Complement.Should().Be("Apto 42");
        response.Role.Should().Be(UserRole.Customer);
        response.Status.Should().Be(UserStatus.Active);
        await repository.Received(1).AddAsync(Arg.Is<User>(u =>
            u.FullName == "Maria Silva" &&
            u.Email.Value == "maria.silva@micromob.com" &&
            u.Cpf.Value == ValidCpf1 &&
            u.Address.ZipCode == "01310100"));
    }

    [Fact]
    public async Task CreateUserService_RejectsNullRequestWithoutRepositoryCalls()
    {
        var repository = Substitute.For<IUserRepository>();
        var service = new CreateUserService(repository, NullLogger<CreateUserService>.Instance);

        var act = () => service.ExecuteAsync(null!);

        await act.Should().ThrowAsync<UserException>();
        await repository.DidNotReceive().ExistsByEmailAsync(Arg.Any<Email>());
        await repository.DidNotReceive().ExistsByCpfAsync(Arg.Any<Cpf>());
        await repository.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task CreateUserService_NormalizesFormattedCpfWhenCreatingUser()
    {
        var repository = Substitute.For<IUserRepository>();
        var service = new CreateUserService(repository, NullLogger<CreateUserService>.Instance);

        var response = await service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "maria@micromob.com",
            ValidCpf1Formatted,
            SampleAddressRequest(),
            UserRole.Customer));

        response.Cpf.Should().Be("***.982.247-**");
        await repository.Received(1).AddAsync(Arg.Is<User>(u => u.Cpf.Value == ValidCpf1));
    }

    [Fact]
    public async Task CreateUserService_RejectsInvalidCpfBeforeQueryingRepository()
    {
        var repository = Substitute.For<IUserRepository>();
        var service = new CreateUserService(repository, NullLogger<CreateUserService>.Instance);

        var act = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "maria@micromob.com",
            "11111111111",
            SampleAddressRequest(),
            UserRole.Customer));

        (await act.Should().ThrowAsync<UserException>()).Which.ParamName.Should().Be("cpf");
        await repository.DidNotReceive().ExistsByEmailAsync(Arg.Any<Email>());
        await repository.DidNotReceive().ExistsByCpfAsync(Arg.Any<Cpf>());
        await repository.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task CreateUserService_RejectsNullAndInvalidAddressWithoutQueryingRepository()
    {
        var repository = Substitute.For<IUserRepository>();
        var service = new CreateUserService(repository, NullLogger<CreateUserService>.Instance);

        var actNull = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "maria@micromob.com",
            ValidCpf1,
            null!,
            UserRole.Customer));

        var actInvalid = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "maria@micromob.com",
            ValidCpf1,
            new AddressRequest("Av. Paulista", "1000", "Bela Vista", "São Paulo", "XX", "01310100", null),
            UserRole.Customer));

        (await actNull.Should().ThrowAsync<UserException>()).Which.ParamName.Should().Be("Address");
        await actInvalid.Should().ThrowAsync<ArgumentException>();
        await repository.DidNotReceive().ExistsByEmailAsync(Arg.Any<Email>());
        await repository.DidNotReceive().ExistsByCpfAsync(Arg.Any<Cpf>());
        await repository.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task CreateUserService_RejectsDuplicateEmailWithoutCheckingCpfOrAdding()
    {
        var repository = Substitute.For<IUserRepository>();
        repository.ExistsByEmailAsync(Email.Create("maria@micromob.com")).Returns(true);
        var service = new CreateUserService(repository, NullLogger<CreateUserService>.Instance);

        var act = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "MARIA@micromob.com",
            ValidCpf1,
            SampleAddressRequest(),
            UserRole.Customer));

        (await act.Should().ThrowAsync<ConflictException>()).Which.ParamName.Should().Be("Email");
        await repository.DidNotReceive().ExistsByCpfAsync(Arg.Any<Cpf>());
        await repository.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task CreateUserService_RejectsDuplicateCpfWithoutAdding()
    {
        var repository = Substitute.For<IUserRepository>();
        repository.ExistsByEmailAsync(Arg.Any<Email>()).Returns(false);
        repository.ExistsByCpfAsync(Cpf.Create(ValidCpf1)).Returns(true);
        var service = new CreateUserService(repository, NullLogger<CreateUserService>.Instance);

        var act = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "maria@micromob.com",
            ValidCpf1,
            SampleAddressRequest(),
            UserRole.Customer));

        (await act.Should().ThrowAsync<ConflictException>()).Which.ParamName.Should().Be("Cpf");
        await repository.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task CreateUserService_NeverLogsConfidentialUserData()
    {
        var repository = Substitute.For<IUserRepository>();
        var logger = new CapturingLogger<CreateUserService>();
        var service = new CreateUserService(repository, logger);

        await service.ExecuteAsync(new CreateUserRequest(
            "Maria Confidencial",
            "maria.secreta@micromob.com",
            ValidCpf1,
            new AddressRequest("Rua Secreta", "999", "Bairro Privado", "São Paulo", "SP", "01310100", "Bloco Z"),
            UserRole.Customer));

        repository.ExistsByEmailAsync(Arg.Any<Email>()).Returns(true);
        var conflictAct = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Confidencial",
            "maria.secreta@micromob.com",
            ValidCpf1,
            SampleAddressRequest(),
            UserRole.Customer));
        await conflictAct.Should().ThrowAsync<ConflictException>();

        var invalidAddressAct = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Confidencial",
            "maria.secreta@micromob.com",
            ValidCpf1,
            new AddressRequest("Rua Secreta", "999", "Bairro Privado", "São Paulo", "ZZ", "01310100", "Bloco Z"),
            UserRole.Customer));
        await invalidAddressAct.Should().ThrowAsync<ArgumentException>();

        var allLogs = string.Join(Environment.NewLine, logger.Messages);
        allLogs.Should().NotContain("Maria Confidencial");
        allLogs.Should().NotContain("maria.secreta@micromob.com");
        allLogs.Should().NotContain(ValidCpf1);
        allLogs.Should().NotContain("Rua Secreta");
        allLogs.Should().NotContain("Bairro Privado");
        allLogs.Should().NotContain("01310100");
        allLogs.Should().NotContain("Bloco Z");
        allLogs.Should().NotContain("ZZ");
    }

    [Fact]
    public async Task GetAllUsersService_ReturnsCompactSummaryUsersAndPassesFilters()
    {
        var repository = Substitute.For<IUserRepository>();
        var users = new[]
        {
            new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer),
            new User("Carlos Lima", Email.Create("carlos@micromob.com"), Cpf.Create(ValidCpf2), SampleAddress(complement: null), UserRole.Operator)
        };
        repository.GetAllAsync(UserRole.Customer, UserStatus.Active).Returns(users);
        var service = new GetAllUsersService(repository, NullLogger<GetAllUsersService>.Instance);

        var response = (await service.ExecuteAsync(UserRole.Customer, UserStatus.Active)).ToList();

        response.Should().HaveCount(2);
        response.Should().AllBeOfType<UserSummaryResponse>();
        response[0].Should().BeEquivalentTo(new UserSummaryResponse(0, "Maria Silva", "maria@micromob.com", UserRole.Customer));
        response[1].Should().BeEquivalentTo(new UserSummaryResponse(0, "Carlos Lima", "carlos@micromob.com", UserRole.Operator));
        await repository.Received(1).GetAllAsync(UserRole.Customer, UserStatus.Active);
    }

    [Theory]
    [InlineData((UserRole)0)]
    [InlineData((UserRole)99)]
    public async Task GetAllUsersService_RejectsInvalidRoleFilter(UserRole role)
    {
        var repository = Substitute.For<IUserRepository>();
        var service = new GetAllUsersService(repository, NullLogger<GetAllUsersService>.Instance);

        var act = () => service.ExecuteAsync(role: role);

        (await act.Should().ThrowAsync<UserException>()).Which.ParamName.Should().Be("role");
        await repository.DidNotReceive().GetAllAsync(Arg.Any<UserRole?>(), Arg.Any<UserStatus?>());
    }

    [Theory]
    [InlineData((UserStatus)0)]
    [InlineData((UserStatus)99)]
    public async Task GetAllUsersService_RejectsInvalidStatusFilter(UserStatus status)
    {
        var repository = Substitute.For<IUserRepository>();
        var service = new GetAllUsersService(repository, NullLogger<GetAllUsersService>.Instance);

        var act = () => service.ExecuteAsync(status: status);

        (await act.Should().ThrowAsync<UserException>()).Which.ParamName.Should().Be("status");
        await repository.DidNotReceive().GetAllAsync(Arg.Any<UserRole?>(), Arg.Any<UserStatus?>());
    }

    [Fact]
    public async Task GetUserService_ReturnsFullUserWithMaskedCpfWhenFound()
    {
        const long userId = 10;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Admin);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns(user);
        var service = new GetUserService(repository, NullLogger<GetUserService>.Instance);

        var response = await service.ExecuteAsync(userId);

        response.FullName.Should().Be("Maria Silva");
        response.Email.Should().Be("maria@micromob.com");
        response.Cpf.Should().Be("***.982.247-**");
        response.Address.Street.Should().Be("Av. Paulista");
        response.Address.Number.Should().Be("1000");
        response.Address.ZipCode.Should().Be("01310100");
        response.Role.Should().Be(UserRole.Admin);
    }

    [Fact]
    public async Task GetUserService_ThrowsNotFoundWhenMissing()
    {
        const long userId = 999;
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns((User?)null);
        var service = new GetUserService(repository, NullLogger<GetUserService>.Instance);

        var act = () => service.ExecuteAsync(userId);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateUserService_UpdatesUserAndChecksEmailConflictWhenEmailChanges()
    {
        const long userId = 5;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer);
        var newEmail = Email.Create("maria.souza@micromob.com");
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns(user);
        repository.ExistsByEmailExcludingIdAsync(newEmail, userId).Returns(false);
        var service = new UpdateUserService(repository, NullLogger<UpdateUserService>.Instance);

        var response = await service.ExecuteAsync(userId, new UpdateUserRequest(
            "Maria Souza",
            "MARIA.SOUZA@micromob.com",
            new AddressRequest("Rua Augusta", "500", "Consolação", "São Paulo", "SP", "01305000", null),
            UserRole.Operator));

        response.FullName.Should().Be("Maria Souza");
        response.Email.Should().Be("maria.souza@micromob.com");
        response.Cpf.Should().Be("***.982.247-**");
        response.Address.Street.Should().Be("Rua Augusta");
        response.Address.Number.Should().Be("500");
        response.Address.ZipCode.Should().Be("01305000");
        response.Address.Complement.Should().BeNull();
        response.Role.Should().Be(UserRole.Operator);
        await repository.Received(1).ExistsByEmailExcludingIdAsync(newEmail, userId);
        await repository.Received(1).UpdateAsync(user);
    }

    [Fact]
    public async Task UpdateUserService_SkipsEmailConflictLookupWhenEmailIsUnchanged()
    {
        const long userId = 5;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns(user);
        var service = new UpdateUserService(repository, NullLogger<UpdateUserService>.Instance);

        var response = await service.ExecuteAsync(userId, new UpdateUserRequest(
            "Maria Silva Atualizada",
            "  MARIA@micromob.com  ",
            SampleAddressRequest(),
            UserRole.Operator));

        response.FullName.Should().Be("Maria Silva Atualizada");
        response.Role.Should().Be(UserRole.Operator);
        await repository.DidNotReceive().ExistsByEmailExcludingIdAsync(Arg.Any<Email>(), Arg.Any<long>());
        await repository.Received(1).UpdateAsync(user);
    }

    [Fact]
    public async Task UpdateUserService_RejectsNullOrInvalidAddressWithoutConflictLookupOrUpdate()
    {
        const long userId = 5;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns(user);
        var service = new UpdateUserService(repository, NullLogger<UpdateUserService>.Instance);

        var actNull = () => service.ExecuteAsync(userId, new UpdateUserRequest("Maria Silva", "novo@micromob.com", null!, UserRole.Customer));
        var actInvalid = () => service.ExecuteAsync(userId, new UpdateUserRequest(
            "Maria Silva",
            "novo@micromob.com",
            new AddressRequest("Rua A", "10", "Centro", "Curitiba", "ZZ", "80000123", null),
            UserRole.Customer));

        (await actNull.Should().ThrowAsync<UserException>()).Which.ParamName.Should().Be("Address");
        await actInvalid.Should().ThrowAsync<ArgumentException>();
        await repository.DidNotReceive().ExistsByEmailExcludingIdAsync(Arg.Any<Email>(), Arg.Any<long>());
        await repository.DidNotReceive().UpdateAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task UpdateUserService_RejectsConflictingEmailWithoutUpdating()
    {
        const long userId = 5;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer);
        var takenEmail = Email.Create("carlos@micromob.com");
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns(user);
        repository.ExistsByEmailExcludingIdAsync(takenEmail, userId).Returns(true);
        var service = new UpdateUserService(repository, NullLogger<UpdateUserService>.Instance);

        var act = () => service.ExecuteAsync(userId, new UpdateUserRequest("Maria Silva", "carlos@micromob.com", SampleAddressRequest(), UserRole.Customer));

        (await act.Should().ThrowAsync<ConflictException>()).Which.ParamName.Should().Be("Email");
        user.Email.Value.Should().Be("maria@micromob.com");
        await repository.DidNotReceive().UpdateAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task UpdateUserService_ThrowsNotFoundWhenMissing()
    {
        const long userId = 999;
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns((User?)null);
        var service = new UpdateUserService(repository, NullLogger<UpdateUserService>.Instance);

        var act = () => service.ExecuteAsync(userId, new UpdateUserRequest("Maria Silva", "maria@micromob.com", SampleAddressRequest(), UserRole.Customer));

        await act.Should().ThrowAsync<NotFoundException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task ChangeUserStatusService_UpdatesStatusWhenDifferent()
    {
        const long userId = 8;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns(user);
        var service = new ChangeUserStatusService(repository, NullLogger<ChangeUserStatusService>.Instance);

        var response = await service.ExecuteAsync(userId, new UpdateUserStatusRequest(UserStatus.Inactive));

        response.Status.Should().Be(UserStatus.Inactive);
        await repository.Received(1).UpdateAsync(user);
    }

    [Fact]
    public async Task ChangeUserStatusService_SkipsPersistenceWhenStatusIsUnchanged()
    {
        const long userId = 8;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns(user);
        var service = new ChangeUserStatusService(repository, NullLogger<ChangeUserStatusService>.Instance);

        var response = await service.ExecuteAsync(userId, new UpdateUserStatusRequest(UserStatus.Active));

        response.Status.Should().Be(UserStatus.Active);
        await repository.DidNotReceive().UpdateAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task ChangeUserStatusService_ThrowsNotFoundWhenMissing()
    {
        const long userId = 999;
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns((User?)null);
        var service = new ChangeUserStatusService(repository, NullLogger<ChangeUserStatusService>.Instance);

        var act = () => service.ExecuteAsync(userId, new UpdateUserStatusRequest(UserStatus.Inactive));

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Theory]
    [InlineData((UserStatus)0)]
    [InlineData((UserStatus)99)]
    public async Task ChangeUserStatusService_RejectsInvalidStatusWithoutUpdating(UserStatus invalidStatus)
    {
        const long userId = 8;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns(user);
        var service = new ChangeUserStatusService(repository, NullLogger<ChangeUserStatusService>.Instance);

        var act = () => service.ExecuteAsync(userId, new UpdateUserStatusRequest(invalidStatus));

        await act.Should().ThrowAsync<UserException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task DeleteUserService_DeactivatesUserAndPersists()
    {
        const long userId = 12;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdWithStationsAsync(userId).Returns(user);
        var service = new DeleteUserService(repository, NullLogger<DeleteUserService>.Instance);

        await service.ExecuteAsync(userId);

        user.IsActive.Should().BeFalse();
        user.Status.Should().Be(UserStatus.Inactive);
        await repository.Received(1).UpdateAsync(user);
    }

    [Fact]
    public async Task DeleteUserService_RejectsUserWithActiveStationWithoutPersisting()
    {
        const long userId = 12;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer);
        user.AddStation(new Station(userId, "Estação Central", SampleAddress(), 10, true, null, null, StationStatus.Active));
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdWithStationsAsync(userId).Returns(user);
        var service = new DeleteUserService(repository, NullLogger<DeleteUserService>.Instance);

        var act = () => service.ExecuteAsync(userId);

        await act.Should().ThrowAsync<UserException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task DeleteUserService_ThrowsNotFoundWhenMissing()
    {
        const long userId = 999;
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdWithStationsAsync(userId).Returns((User?)null);
        var service = new DeleteUserService(repository, NullLogger<DeleteUserService>.Instance);

        var act = () => service.ExecuteAsync(userId);

        await act.Should().ThrowAsync<NotFoundException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task UserAuthorizationService_AllowsCustomerForOccupyAndReleaseButDeniesAdminAndOperatorOperations()
    {
        const long customerId = 1;
        var customer = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(customerId).Returns(customer);
        var service = new UserAuthorizationService(repository, NullLogger<UserAuthorizationService>.Instance);

        var allowOccupyOrRelease = () => service.EnsureUserHasRoleAsync(customerId, UserRole.Customer, UserRole.Operator, UserRole.Admin);
        var denyManagement = () => service.EnsureUserHasRoleAsync(customerId, UserRole.Operator, UserRole.Admin);

        await allowOccupyOrRelease.Should().NotThrowAsync();
        await denyManagement.Should().ThrowAsync<ForbiddenException>();
    }

    [Theory]
    [InlineData(UserRole.Operator)]
    [InlineData(UserRole.Admin)]
    public async Task UserAuthorizationService_AllowsActiveOperatorAndAdminForManagementAndOccupancy(UserRole role)
    {
        const long userId = 2;
        var user = new User("Carlos Lima", Email.Create("carlos@micromob.com"), Cpf.Create(ValidCpf2), SampleAddress(), role);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns(user);
        var service = new UserAuthorizationService(repository, NullLogger<UserAuthorizationService>.Instance);

        await FluentActions.Invoking(() => service.EnsureUserHasRoleAsync(userId, UserRole.Operator, UserRole.Admin))
            .Should().NotThrowAsync();
        await FluentActions.Invoking(() => service.EnsureUserHasRoleAsync(userId, UserRole.Customer, UserRole.Operator, UserRole.Admin))
            .Should().NotThrowAsync();
    }

    [Fact]
    public async Task UserAuthorizationService_RejectsInvalidIdMissingUserAndInactiveUser()
    {
        var inactiveOperator = new User("Carlos Lima", Email.Create("carlos@micromob.com"), Cpf.Create(ValidCpf2), SampleAddress(), UserRole.Operator);
        inactiveOperator.ChangeStatus(UserStatus.Inactive);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(999).Returns((User?)null);
        repository.GetByIdAsync(3).Returns(inactiveOperator);
        var service = new UserAuthorizationService(repository, NullLogger<UserAuthorizationService>.Instance);

        await FluentActions.Invoking(() => service.EnsureUserHasRoleAsync(0, UserRole.Customer))
            .Should().ThrowAsync<ForbiddenException>();
        await FluentActions.Invoking(() => service.EnsureUserHasRoleAsync(999, UserRole.Customer))
            .Should().ThrowAsync<ForbiddenException>();
        await FluentActions.Invoking(() => service.EnsureUserHasRoleAsync(3, UserRole.Operator))
            .Should().ThrowAsync<ForbiddenException>();
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }
    }
}
