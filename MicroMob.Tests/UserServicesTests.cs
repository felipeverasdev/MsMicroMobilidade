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
    private const string ValidPassword = "Password123";
    private const string ValidPasswordHash = "$2a$11$hashedpasswordvalue";

    private static Address SampleAddress(string? complement = "Apto 42")
        => Address.Create("Av. Paulista", "1000", "Bela Vista", "São Paulo", "SP", "01310100", complement);

    private static AddressRequest SampleAddressRequest(string? complement = "Apto 42")
        => new("Av. Paulista", "1000", "Bela Vista", "São Paulo", "SP", "01310100", complement);

    private static IPasswordHasher CreateHasherMock()
    {
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.Hash(Arg.Any<string>()).Returns(ValidPasswordHash);
        return hasher;
    }

    [Fact]
    public async Task CreateUserService_CreatesValidUserWithHashedPasswordAndReturnsMaskedCpf()
    {
        var repository = Substitute.For<IUserRepository>();
        var hasher = CreateHasherMock();
        var service = new CreateUserService(repository, hasher, NullLogger<CreateUserService>.Instance);

        var response = await service.ExecuteAsync(new CreateUserRequest(
            "  Maria Silva  ",
            "  Maria.Silva@MicroMob.COM ",
            ValidCpf1,
            SampleAddressRequest(),
            UserRole.Customer,
            ValidPassword));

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
        hasher.Received(1).Hash(ValidPassword);
        await repository.Received(1).AddAsync(Arg.Is<User>(u =>
            u.FullName == "Maria Silva" &&
            u.Email.Value == "maria.silva@micromob.com" &&
            u.Cpf.Value == ValidCpf1 &&
            u.PasswordHash == ValidPasswordHash));
    }

    [Fact]
    public async Task CreateUserService_RejectsNullRequestWithoutRepositoryCalls()
    {
        var repository = Substitute.For<IUserRepository>();
        var hasher = CreateHasherMock();
        var service = new CreateUserService(repository, hasher, NullLogger<CreateUserService>.Instance);

        var act = () => service.ExecuteAsync(null!);

        await act.Should().ThrowAsync<UserException>();
        await repository.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345")]
    public async Task CreateUserService_RejectsWeakOrBlankPassword(string? password)
    {
        var repository = Substitute.For<IUserRepository>();
        var hasher = CreateHasherMock();
        var service = new CreateUserService(repository, hasher, NullLogger<CreateUserService>.Instance);

        var act = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "maria@micromob.com",
            ValidCpf1,
            SampleAddressRequest(),
            UserRole.Customer,
            password!));

        (await act.Should().ThrowAsync<UserException>()).Which.ParamName.Should().Be("password");
        hasher.DidNotReceive().Hash(Arg.Any<string>());
        await repository.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task CreateUserService_RejectsAdminRoleAssignment()
    {
        var repository = Substitute.For<IUserRepository>();
        var hasher = CreateHasherMock();
        var service = new CreateUserService(repository, hasher, NullLogger<CreateUserService>.Instance);

        var act = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "maria@micromob.com",
            ValidCpf1,
            SampleAddressRequest(),
            UserRole.Admin,
            ValidPassword), UserRole.Admin);

        (await act.Should().ThrowAsync<UserException>()).Which.ParamName.Should().Be("role");
        hasher.DidNotReceive().Hash(Arg.Any<string>());
        await repository.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task CreateUserService_NormalizesFormattedCpfWhenCreatingUser()
    {
        var repository = Substitute.For<IUserRepository>();
        var service = new CreateUserService(repository, CreateHasherMock(), NullLogger<CreateUserService>.Instance);

        var response = await service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "maria@micromob.com",
            ValidCpf1Formatted,
            SampleAddressRequest(),
            UserRole.Customer,
            ValidPassword));

        response.Cpf.Should().Be("***.982.247-**");
        await repository.Received(1).AddAsync(Arg.Is<User>(u => u.Cpf.Value == ValidCpf1));
    }

    [Fact]
    public async Task CreateUserService_RejectsInvalidCpfBeforeQueryingRepository()
    {
        var repository = Substitute.For<IUserRepository>();
        var service = new CreateUserService(repository, CreateHasherMock(), NullLogger<CreateUserService>.Instance);

        var act = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "maria@micromob.com",
            "11111111111",
            SampleAddressRequest(),
            UserRole.Customer,
            ValidPassword));

        (await act.Should().ThrowAsync<UserException>()).Which.ParamName.Should().Be("cpf");
        await repository.DidNotReceive().ExistsByEmailAsync(Arg.Any<Email>());
        await repository.DidNotReceive().ExistsByCpfAsync(Arg.Any<Cpf>());
        await repository.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task CreateUserService_RejectsNullAndInvalidAddressWithoutQueryingRepository()
    {
        var repository = Substitute.For<IUserRepository>();
        var service = new CreateUserService(repository, CreateHasherMock(), NullLogger<CreateUserService>.Instance);

        var actNull = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "maria@micromob.com",
            ValidCpf1,
            null!,
            UserRole.Customer,
            ValidPassword));

        var actInvalid = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "maria@micromob.com",
            ValidCpf1,
            new AddressRequest("Av. Paulista", "1000", "Bela Vista", "São Paulo", "XX", "01310100", null),
            UserRole.Customer,
            ValidPassword));

        (await actNull.Should().ThrowAsync<UserException>()).Which.ParamName.Should().Be("Address");
        await actInvalid.Should().ThrowAsync<ArgumentException>();
        await repository.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task CreateUserService_RejectsDuplicateEmailWithoutCheckingCpfOrAdding()
    {
        var repository = Substitute.For<IUserRepository>();
        repository.ExistsByEmailAsync(Email.Create("maria@micromob.com")).Returns(true);
        var service = new CreateUserService(repository, CreateHasherMock(), NullLogger<CreateUserService>.Instance);

        var act = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "MARIA@micromob.com",
            ValidCpf1,
            SampleAddressRequest(),
            UserRole.Customer,
            ValidPassword));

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
        var service = new CreateUserService(repository, CreateHasherMock(), NullLogger<CreateUserService>.Instance);

        var act = () => service.ExecuteAsync(new CreateUserRequest(
            "Maria Silva",
            "maria@micromob.com",
            ValidCpf1,
            SampleAddressRequest(),
            UserRole.Customer,
            ValidPassword));

        (await act.Should().ThrowAsync<ConflictException>()).Which.ParamName.Should().Be("Cpf");
        await repository.DidNotReceive().AddAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task CreateUserService_NeverLogsConfidentialUserData()
    {
        var repository = Substitute.For<IUserRepository>();
        var logger = new CapturingLogger<CreateUserService>();
        var service = new CreateUserService(repository, CreateHasherMock(), logger);

        await service.ExecuteAsync(new CreateUserRequest(
            "Maria Confidencial",
            "maria.secreta@micromob.com",
            ValidCpf1,
            new AddressRequest("Rua Secreta", "999", "Bairro Privado", "São Paulo", "SP", "01310100", "Bloco Z"),
            UserRole.Customer,
            "SuperSecretPass99"));

        var allLogs = string.Join(Environment.NewLine, logger.Messages);
        allLogs.Should().NotContain("Maria Confidencial");
        allLogs.Should().NotContain("maria.secreta@micromob.com");
        allLogs.Should().NotContain(ValidCpf1);
        allLogs.Should().NotContain("SuperSecretPass99");
        allLogs.Should().NotContain(ValidPasswordHash);
    }

    [Fact]
    public async Task GetAllUsersService_ReturnsPagedSummaryUsersAndPassesFilters()
    {
        var repository = Substitute.For<IUserRepository>();
        var pagination = new PaginationRequest(2, 2);
        var users = new[]
        {
            new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash),
            new User("Carlos Lima", Email.Create("carlos@micromob.com"), Cpf.Create(ValidCpf2), SampleAddress(complement: null), UserRole.Operator, ValidPasswordHash)
        };
        repository.GetAllAsync(pagination, UserRole.Customer, UserStatus.Active)
            .Returns(((IReadOnlyCollection<User>)users, 5));
        var service = new GetAllUsersService(repository, NullLogger<GetAllUsersService>.Instance);

        var response = await service.ExecuteAsync(pagination, UserRole.Customer, UserStatus.Active);

        response.Items.Should().HaveCount(2);
        response.Page.Should().Be(2);
        response.PageSize.Should().Be(2);
        response.TotalCount.Should().Be(5);
        response.TotalPages.Should().Be(3);
        response.HasPrevious.Should().BeTrue();
        response.HasNext.Should().BeTrue();
        response.Items.Should().BeEquivalentTo(new[]
        {
            new UserSummaryResponse(0, "Maria Silva", "maria@micromob.com", UserRole.Customer),
            new UserSummaryResponse(0, "Carlos Lima", "carlos@micromob.com", UserRole.Operator)
        });
        await repository.Received(1).GetAllAsync(pagination, UserRole.Customer, UserStatus.Active);
    }

    [Fact]
    public async Task GetAllUsersService_UsesDefaultPaginationWhenNull()
    {
        var repository = Substitute.For<IUserRepository>();
        repository.GetAllAsync(Arg.Any<PaginationRequest>(), null, null)
            .Returns(((IReadOnlyCollection<User>)Array.Empty<User>(), 0));
        var service = new GetAllUsersService(repository, NullLogger<GetAllUsersService>.Instance);

        var response = await service.ExecuteAsync();

        response.Items.Should().BeEmpty();
        response.Page.Should().Be(PaginationRequest.DefaultPage);
        response.PageSize.Should().Be(PaginationRequest.DefaultPageSize);
        response.TotalCount.Should().Be(0);
        response.TotalPages.Should().Be(0);
        response.HasPrevious.Should().BeFalse();
        response.HasNext.Should().BeFalse();
        await repository.Received(1).GetAllAsync(
            Arg.Is<PaginationRequest>(p => p.Page == PaginationRequest.DefaultPage && p.PageSize == PaginationRequest.DefaultPageSize),
            null,
            null);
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
        await repository.DidNotReceive().GetAllAsync(Arg.Any<PaginationRequest>(), Arg.Any<UserRole?>(), Arg.Any<UserStatus?>());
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
        await repository.DidNotReceive().GetAllAsync(Arg.Any<PaginationRequest>(), Arg.Any<UserRole?>(), Arg.Any<UserStatus?>());
    }

    [Fact]
    public async Task GetUserService_ReturnsFullUserWithMaskedCpfWhenFound()
    {
        const long userId = 10;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Admin, ValidPasswordHash);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns(user);
        var service = new GetUserService(repository, NullLogger<GetUserService>.Instance);

        var response = await service.ExecuteAsync(userId);

        response.FullName.Should().Be("Maria Silva");
        response.Email.Should().Be("maria@micromob.com");
        response.Cpf.Should().Be("***.982.247-**");
        response.Role.Should().Be(UserRole.Admin);
    }

    [Fact]
    public async Task GetUserService_ThrowsNotFoundWhenMissing()
    {
        const long userId = 999;
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns((User?)null);
        var service = new GetUserService(repository, NullLogger<GetUserService>.Instance);

        await FluentActions.Invoking(() => service.ExecuteAsync(userId))
            .Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateUserService_UpdatesUserAndChecksEmailConflictWhenEmailChanges()
    {
        const long userId = 5;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);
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
        response.Role.Should().Be(UserRole.Operator);
        await repository.Received(1).UpdateAsync(user);
    }

    [Fact]
    public async Task ChangeUserStatusService_UpdatesStatusWhenDifferent()
    {
        const long userId = 8;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId).Returns(user);
        var service = new ChangeUserStatusService(repository, NullLogger<ChangeUserStatusService>.Instance);

        var response = await service.ExecuteAsync(userId, new UpdateUserStatusRequest(UserStatus.Inactive));

        response.Status.Should().Be(UserStatus.Inactive);
        await repository.Received(1).UpdateAsync(user);
    }

    [Fact]
    public async Task DeleteUserService_AllowsAdminToDeleteAnotherUser()
    {
        const long targetUserId = 12;
        const long adminId = 1;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdWithStationsAsync(targetUserId).Returns(user);
        var vehicleRepository = Substitute.For<IVehicleRepository>();
        var service = new DeleteUserService(repository, vehicleRepository, NullLogger<DeleteUserService>.Instance);

        await service.ExecuteAsync(targetUserId, adminId, UserRole.Admin);

        user.IsActive.Should().BeFalse();
        user.Status.Should().Be(UserStatus.Inactive);
        await repository.Received(1).UpdateAsync(user);
    }

    [Theory]
    [InlineData(UserRole.Customer)]
    [InlineData(UserRole.Operator)]
    public async Task DeleteUserService_AllowsLowerRoleToDeleteSelf(UserRole role)
    {
        const long userId = 12;
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), role, ValidPasswordHash);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdWithStationsAsync(userId).Returns(user);
        var vehicleRepository = Substitute.For<IVehicleRepository>();
        var service = new DeleteUserService(repository, vehicleRepository, NullLogger<DeleteUserService>.Instance);

        await service.ExecuteAsync(userId, userId, role);

        user.IsActive.Should().BeFalse();
        await repository.Received(1).UpdateAsync(user);
    }

    [Theory]
    [InlineData(UserRole.Customer)]
    [InlineData(UserRole.Operator)]
    public async Task DeleteUserService_RejectsLowerRoleDeletingAnotherUser(UserRole role)
    {
        var repository = Substitute.For<IUserRepository>();
        var vehicleRepository = Substitute.For<IVehicleRepository>();
        var service = new DeleteUserService(repository, vehicleRepository, NullLogger<DeleteUserService>.Instance);

        var act = () => service.ExecuteAsync(12, 5, role);

        await act.Should().ThrowAsync<ForbiddenException>();
        await repository.DidNotReceive().GetByIdWithStationsAsync(Arg.Any<long>());
        await repository.DidNotReceive().UpdateAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task DeleteUserService_RejectsAdminDeletingOwnAccount()
    {
        const long adminId = 1;
        var admin = new User("Root", Email.Create("root@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Admin, ValidPasswordHash);
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdWithStationsAsync(adminId).Returns(admin);
        var vehicleRepository = Substitute.For<IVehicleRepository>();
        var service = new DeleteUserService(repository, vehicleRepository, NullLogger<DeleteUserService>.Instance);

        var act = () => service.ExecuteAsync(adminId, adminId, UserRole.Admin);

        await act.Should().ThrowAsync<UserException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<User>());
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
