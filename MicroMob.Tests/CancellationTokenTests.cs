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
    public async Task GetAllUsersService_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IUserRepository>();
        var pagination = new PaginationRequest(1, 10);
        repository.GetAllAsync(pagination, UserRole.Customer, UserStatus.Active, cts.Token)
            .Returns(((IReadOnlyCollection<User>)Array.Empty<User>(), 0));
        var service = new GetAllUsersService(repository, NullLogger<GetAllUsersService>.Instance);

        await service.ExecuteAsync(pagination, UserRole.Customer, UserStatus.Active, cts.Token);

        await repository.Received(1).GetAllAsync(pagination, UserRole.Customer, UserStatus.Active, cts.Token);
    }

    [Fact]
    public async Task GetUserService_ExecuteAsync_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(1, cts.Token).Returns(SampleUser());
        var service = new GetUserService(repository, NullLogger<GetUserService>.Instance);

        await service.ExecuteAsync(1, cts.Token);

        await repository.Received(1).GetByIdAsync(1, cts.Token);
    }

    [Fact]
    public async Task GetUserService_GetByEmailAsync_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IUserRepository>();
        var email = Email.Create("maria@micromob.com");
        repository.GetByEmailAsync(email, cts.Token).Returns(SampleUser());
        var service = new GetUserService(repository, NullLogger<GetUserService>.Instance);

        await service.GetByEmailAsync("maria@micromob.com", cts.Token);

        await repository.Received(1).GetByEmailAsync(email, cts.Token);
    }

    [Fact]
    public async Task GetAllStationsService_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IStationRepository>();
        var pagination = new PaginationRequest(1, 10);
        repository.GetAllAsync(pagination, cts.Token)
            .Returns(((IReadOnlyCollection<Station>)Array.Empty<Station>(), 0));
        var service = new GetAllStationsService(repository, NullLogger<GetAllStationsService>.Instance);

        await service.ExecuteAsync(pagination, cts.Token);

        await repository.Received(1).GetAllAsync(pagination, cts.Token);
    }

    [Fact]
    public async Task GetStationService_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(1, cts.Token).Returns(SampleStation());
        var service = new GetStationService(repository, NullLogger<GetStationService>.Instance);

        await service.ExecuteAsync(1, cts.Token);

        await repository.Received(1).GetByIdWithSpacesAsync(1, cts.Token);
    }

    [Fact]
    public async Task GetAllSpacesService_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<ISpaceRepository>();
        var pagination = new PaginationRequest(1, 10);
        repository.GetAllAsync(pagination, 3, cts.Token)
            .Returns(((IReadOnlyCollection<Space>)Array.Empty<Space>(), 0));
        var service = new GetAllSpacesService(repository, NullLogger<GetAllSpacesService>.Instance);

        await service.ExecuteAsync(pagination, 3, cts.Token);

        await repository.Received(1).GetAllAsync(pagination, 3, cts.Token);
    }

    [Fact]
    public async Task GetSpaceService_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<ISpaceRepository>();
        repository.GetByIdAsync(1, cts.Token).Returns(SampleSpace());
        var service = new GetSpaceService(repository, NullLogger<GetSpaceService>.Instance);

        await service.ExecuteAsync(1, cts.Token);

        await repository.Received(1).GetByIdAsync(1, cts.Token);
    }

    [Fact]
    public async Task GetAllVehiclesService_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IVehicleRepository>();
        var pagination = new PaginationRequest(1, 10);
        repository.GetAllAsync(pagination, VehicleType.Scooter, VehicleStatus.Available, true, null, cts.Token)
            .Returns(((IReadOnlyCollection<Vehicle>)Array.Empty<Vehicle>(), 0));
        var service = new GetAllVehiclesService(repository, NullLogger<GetAllVehiclesService>.Instance);

        await service.ExecuteAsync(pagination, VehicleType.Scooter, VehicleStatus.Available, true, null, cts.Token);

        await repository.Received(1).GetAllAsync(pagination, VehicleType.Scooter, VehicleStatus.Available, true, null, cts.Token);
    }

    [Fact]
    public async Task GetVehicleService_ForwardsCancellationTokenToRepository()
    {
        using var cts = new CancellationTokenSource();
        var repository = Substitute.For<IVehicleRepository>();
        repository.GetByIdAsync(1, cts.Token).Returns(SampleVehicle());
        var service = new GetVehicleService(repository, NullLogger<GetVehicleService>.Instance);

        await service.ExecuteAsync(1, cts.Token);

        await repository.Received(1).GetByIdAsync(1, cts.Token);
    }

    [Fact]
    public async Task GetAllUsersService_RethrowsOperationCanceledExceptionWithoutLoggingError()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = Substitute.For<IUserRepository>();
        var logger = new RecordingLogger<GetAllUsersService>();
        repository.GetAllAsync(Arg.Any<PaginationRequest>(), null, null, cts.Token)
            .Returns<Task<(IReadOnlyCollection<User>, int)>>(_ => throw new OperationCanceledException(cts.Token));
        var service = new GetAllUsersService(repository, logger);

        var act = () => service.ExecuteAsync(ct: cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        logger.Levels.Should().NotContain(LogLevel.Error);
    }

    [Fact]
    public async Task GetUserService_RethrowsOperationCanceledExceptionWithoutLoggingError()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = Substitute.For<IUserRepository>();
        var logger = new RecordingLogger<GetUserService>();
        repository.GetByIdAsync(1, cts.Token)
            .Returns<Task<User?>>(_ => throw new OperationCanceledException(cts.Token));
        repository.GetByEmailAsync(Arg.Any<Email>(), cts.Token)
            .Returns<Task<User?>>(_ => throw new OperationCanceledException(cts.Token));
        var service = new GetUserService(repository, logger);

        var actById = () => service.ExecuteAsync(1, cts.Token);
        var actByEmail = () => service.GetByEmailAsync("maria@micromob.com", cts.Token);

        await actById.Should().ThrowAsync<OperationCanceledException>();
        await actByEmail.Should().ThrowAsync<OperationCanceledException>();
        logger.Levels.Should().NotContain(LogLevel.Error);
    }

    [Fact]
    public async Task GetAllStationsService_RethrowsOperationCanceledExceptionWithoutLoggingError()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = Substitute.For<IStationRepository>();
        var logger = new RecordingLogger<GetAllStationsService>();
        repository.GetAllAsync(Arg.Any<PaginationRequest>(), cts.Token)
            .Returns<Task<(IReadOnlyCollection<Station>, int)>>(_ => throw new OperationCanceledException(cts.Token));
        var service = new GetAllStationsService(repository, logger);

        var act = () => service.ExecuteAsync(ct: cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        logger.Levels.Should().NotContain(LogLevel.Error);
    }

    [Fact]
    public async Task GetStationService_RethrowsOperationCanceledExceptionWithoutLoggingError()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = Substitute.For<IStationRepository>();
        var logger = new RecordingLogger<GetStationService>();
        repository.GetByIdWithSpacesAsync(1, cts.Token)
            .Returns<Task<Station?>>(_ => throw new OperationCanceledException(cts.Token));
        var service = new GetStationService(repository, logger);

        var act = () => service.ExecuteAsync(1, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        logger.Levels.Should().NotContain(LogLevel.Error);
    }

    [Fact]
    public async Task GetAllSpacesService_RethrowsOperationCanceledExceptionWithoutLoggingError()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = Substitute.For<ISpaceRepository>();
        var logger = new RecordingLogger<GetAllSpacesService>();
        repository.GetAllAsync(Arg.Any<PaginationRequest>(), null, cts.Token)
            .Returns<Task<(IReadOnlyCollection<Space>, int)>>(_ => throw new OperationCanceledException(cts.Token));
        var service = new GetAllSpacesService(repository, logger);

        var act = () => service.ExecuteAsync(ct: cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        logger.Levels.Should().NotContain(LogLevel.Error);
    }

    [Fact]
    public async Task GetSpaceService_RethrowsOperationCanceledExceptionWithoutLoggingError()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = Substitute.For<ISpaceRepository>();
        var logger = new RecordingLogger<GetSpaceService>();
        repository.GetByIdAsync(1, cts.Token)
            .Returns<Task<Space?>>(_ => throw new OperationCanceledException(cts.Token));
        var service = new GetSpaceService(repository, logger);

        var act = () => service.ExecuteAsync(1, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        logger.Levels.Should().NotContain(LogLevel.Error);
    }

    [Fact]
    public async Task GetAllVehiclesService_RethrowsOperationCanceledExceptionWithoutLoggingError()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = Substitute.For<IVehicleRepository>();
        var logger = new RecordingLogger<GetAllVehiclesService>();
        repository.GetAllAsync(Arg.Any<PaginationRequest>(), null, null, null, null, cts.Token)
            .Returns<Task<(IReadOnlyCollection<Vehicle>, int)>>(_ => throw new OperationCanceledException(cts.Token));
        var service = new GetAllVehiclesService(repository, logger);

        var act = () => service.ExecuteAsync(ct: cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        logger.Levels.Should().NotContain(LogLevel.Error);
    }

    [Fact]
    public async Task GetVehicleService_RethrowsOperationCanceledExceptionWithoutLoggingError()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = Substitute.For<IVehicleRepository>();
        var logger = new RecordingLogger<GetVehicleService>();
        repository.GetByIdAsync(1, cts.Token)
            .Returns<Task<Vehicle?>>(_ => throw new OperationCanceledException(cts.Token));
        var service = new GetVehicleService(repository, logger);

        var act = () => service.ExecuteAsync(1, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        logger.Levels.Should().NotContain(LogLevel.Error);
    }

    private static Address SampleAddress() =>
        Address.Create("Rua A", "1", "Centro", "Curitiba", "PR", "80000123");

    private static User SampleUser() =>
        new("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create("52998224725"), SampleAddress(), UserRole.Customer, "hashed-password");

    private static Station SampleStation() =>
        new(1, "Central", SampleAddress(), 4, true, null, null, StationStatus.Active);

    private static Space SampleSpace() =>
        new(3, "A-01", SpaceType.Shared, null, false);

    private static Vehicle SampleVehicle() =>
        new(VehicleType.Scooter, "Xiaomi", "SCT-001", true, 90);

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<LogLevel> Levels { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Levels.Add(logLevel);
        }
    }
}
