using FluentAssertions;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace MicroMob.Tests;

public class CancellationTokenTests
{
    [Fact]
    public async Task UserService_GetAllAsync_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IUserRepository>();
        var pagination = new PaginationRequest(1, 10);
        repository.GetAllAsync(pagination, UserRole.Customer, UserStatus.Active, null, cts.Token)
            .Returns(((IReadOnlyCollection<User>)Array.Empty<User>(), 0));
        var service = CreateUserService(repository);

        await service.GetAllAsync(pagination, UserRole.Customer, UserStatus.Active, null, UserRole.Admin, cts.Token);

        await repository.Received(1).GetAllAsync(pagination, UserRole.Customer, UserStatus.Active, null, cts.Token);
    }

    [Fact]
    public async Task UserService_GetByIdAsync_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(1, cts.Token).Returns(SampleUser());
        var service = CreateUserService(repository);

        await service.GetByIdAsync(1, cts.Token);

        await repository.Received(1).GetByIdAsync(1, cts.Token);
    }

    [Fact]
    public async Task UserService_GetByEmailAsync_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IUserRepository>();
        var email = Email.Create("maria@micromob.com");
        repository.GetByEmailAsync(email, cts.Token).Returns(SampleUser());
        var service = CreateUserService(repository);

        await service.GetByEmailAsync("maria@micromob.com", cts.Token);

        await repository.Received(1).GetByEmailAsync(email, cts.Token);
    }

    [Fact]
    public async Task StationService_GetAllAsync_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IStationRepository>();
        var pagination = new PaginationRequest(1, 10);
        repository.GetAllAsync(pagination, null, null, null, null, cts.Token).Returns(((IReadOnlyCollection<Station>)Array.Empty<Station>(), 0));
        var service = CreateStationService(repository);

        await service.GetAllAsync(pagination, ct: cts.Token);

        await repository.Received(1).GetAllAsync(pagination, null, null, null, null, cts.Token);
    }

    [Fact]
    public async Task StationService_GetByIdAsync_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(1, cts.Token).Returns(SampleStation());
        var service = CreateStationService(repository);

        await service.GetByIdAsync(1, cts.Token);

        await repository.Received(1).GetByIdWithSpacesAsync(1, cts.Token);
    }

    [Fact]
    public async Task SpaceService_GetAllAsync_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<ISpaceRepository>();
        var pagination = new PaginationRequest(1, 10);
        repository.GetAllAsync(pagination, 3, null, null, null, cts.Token).Returns(((IReadOnlyCollection<Space>)Array.Empty<Space>(), 0));
        var service = CreateSpaceService(repository);

        await service.GetAllAsync(pagination, 3, ct: cts.Token);

        await repository.Received(1).GetAllAsync(pagination, 3, null, null, null, cts.Token);
    }

    [Fact]
    public async Task SpaceService_GetByIdAsync_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<ISpaceRepository>();
        repository.GetByIdAsync(1, cts.Token).Returns(SampleSpace());
        var service = CreateSpaceService(repository);

        await service.GetByIdAsync(1, cts.Token);

        await repository.Received(1).GetByIdAsync(1, cts.Token);
    }

    [Fact]
    public async Task VehicleService_GetAllAsync_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IVehicleRepository>();
        var pagination = new PaginationRequest(1, 10);
        repository.GetAllAsync(pagination, VehicleType.Scooter, VehicleStatus.Available, true, null, null, cts.Token)
            .Returns(((IReadOnlyCollection<Vehicle>)Array.Empty<Vehicle>(), 0));
        var service = new VehicleService(repository, NullLogger<VehicleService>.Instance);

        await service.GetAllAsync(pagination, VehicleType.Scooter, VehicleStatus.Available, true, null, null, cts.Token);

        await repository.Received(1).GetAllAsync(pagination, VehicleType.Scooter, VehicleStatus.Available, true, null, null, cts.Token);
    }

    [Fact]
    public async Task VehicleService_GetByIdAsync_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IVehicleRepository>();
        repository.GetByIdAsync(1, cts.Token).Returns(SampleVehicle());
        var service = new VehicleService(repository, NullLogger<VehicleService>.Instance);

        await service.GetByIdAsync(1, cts.Token);

        await repository.Received(1).GetByIdAsync(1, cts.Token);
    }

    [Fact]
    public async Task UserService_RethrowsOperationCanceledExceptionWithoutLoggingError()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = Substitute.For<IUserRepository>();
        var logger = new RecordingLogger<UserService>();
        repository.GetAllAsync(Arg.Any<PaginationRequest>(), null, null, null, cts.Token)
            .Returns<Task<(IReadOnlyCollection<User>, int)>>(_ => throw new OperationCanceledException(cts.Token));
        repository.GetByIdAsync(1, cts.Token).Returns<Task<User?>>(_ => throw new OperationCanceledException(cts.Token));
        repository.GetByEmailAsync(Arg.Any<Email>(), cts.Token).Returns<Task<User?>>(_ => throw new OperationCanceledException(cts.Token));
        var service = CreateUserService(repository, logger);

        await FluentActions.Invoking(() => service.GetAllAsync(ct: cts.Token)).Should().ThrowAsync<OperationCanceledException>();
        await FluentActions.Invoking(() => service.GetByIdAsync(1, cts.Token)).Should().ThrowAsync<OperationCanceledException>();
        await FluentActions.Invoking(() => service.GetByEmailAsync("maria@micromob.com", cts.Token)).Should().ThrowAsync<OperationCanceledException>();
        logger.Levels.Should().NotContain(LogLevel.Error);
    }

    [Fact]
    public async Task StationService_RethrowsOperationCanceledExceptionWithoutLoggingError()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = Substitute.For<IStationRepository>();
        var logger = new RecordingLogger<StationService>();
        repository.GetAllAsync(Arg.Any<PaginationRequest>(), null, null, null, null, cts.Token)
            .Returns<Task<(IReadOnlyCollection<Station>, int)>>(_ => throw new OperationCanceledException(cts.Token));
        repository.GetByIdWithSpacesAsync(1, cts.Token).Returns<Task<Station?>>(_ => throw new OperationCanceledException(cts.Token));
        var service = CreateStationService(repository, logger);

        await FluentActions.Invoking(() => service.GetAllAsync(ct: cts.Token)).Should().ThrowAsync<OperationCanceledException>();
        await FluentActions.Invoking(() => service.GetByIdAsync(1, cts.Token)).Should().ThrowAsync<OperationCanceledException>();
        logger.Levels.Should().NotContain(LogLevel.Error);
    }

    [Fact]
    public async Task SpaceService_RethrowsOperationCanceledExceptionWithoutLoggingError()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = Substitute.For<ISpaceRepository>();
        var logger = new RecordingLogger<SpaceService>();
        repository.GetAllAsync(Arg.Any<PaginationRequest>(), null, null, null, null, cts.Token)
            .Returns<Task<(IReadOnlyCollection<Space>, int)>>(_ => throw new OperationCanceledException(cts.Token));
        repository.GetByIdAsync(1, cts.Token).Returns<Task<Space?>>(_ => throw new OperationCanceledException(cts.Token));
        var service = CreateSpaceService(repository, logger);

        await FluentActions.Invoking(() => service.GetAllAsync(ct: cts.Token)).Should().ThrowAsync<OperationCanceledException>();
        await FluentActions.Invoking(() => service.GetByIdAsync(1, cts.Token)).Should().ThrowAsync<OperationCanceledException>();
        logger.Levels.Should().NotContain(LogLevel.Error);
    }

    [Fact]
    public async Task VehicleService_RethrowsOperationCanceledExceptionWithoutLoggingError()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = Substitute.For<IVehicleRepository>();
        var logger = new RecordingLogger<VehicleService>();
        repository.GetAllAsync(Arg.Any<PaginationRequest>(), null, null, null, null, null, cts.Token)
            .Returns<Task<(IReadOnlyCollection<Vehicle>, int)>>(_ => throw new OperationCanceledException(cts.Token));
        repository.GetByIdAsync(1, cts.Token).Returns<Task<Vehicle?>>(_ => throw new OperationCanceledException(cts.Token));
        var service = new VehicleService(repository, logger);

        await FluentActions.Invoking(() => service.GetAllAsync(ct: cts.Token)).Should().ThrowAsync<OperationCanceledException>();
        await FluentActions.Invoking(() => service.GetByIdAsync(1, cts.Token)).Should().ThrowAsync<OperationCanceledException>();
        logger.Levels.Should().NotContain(LogLevel.Error);
    }

    private static UserService CreateUserService(IUserRepository repository, ILogger<UserService>? logger = null)
        => new(repository, Substitute.For<IVehicleRepository>(), Substitute.For<IPasswordHasher>(), logger ?? NullLogger<UserService>.Instance);

    private static StationService CreateStationService(IStationRepository repository, ILogger<StationService>? logger = null)
        => new(repository, Substitute.For<IUserRepository>(), logger ?? NullLogger<StationService>.Instance);

    private static SpaceService CreateSpaceService(ISpaceRepository repository, ILogger<SpaceService>? logger = null)
        => new(repository, Substitute.For<IStationRepository>(), Substitute.For<IVehicleRepository>(), logger ?? NullLogger<SpaceService>.Instance);

    private static Address SampleAddress() => Address.Create("Rua A", "1", "Centro", "Curitiba", "PR", "80000123");

    private static User SampleUser() =>
        new("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create("52998224725"), SampleAddress(), UserRole.Customer, "hashed-password");

    private static Station SampleStation() => new(1, "Central", SampleAddress(), 4, true, null, null, StationStatus.Active);

    private static Space SampleSpace() => new(3, "A-01", SpaceType.Shared, null, false);

    private static Vehicle SampleVehicle() => new(VehicleType.Scooter, "Xiaomi", "SCT-001", true, 90);

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<LogLevel> Levels { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Levels.Add(logLevel);
        }
    }
}
