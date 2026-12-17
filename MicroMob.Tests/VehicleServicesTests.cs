using FluentAssertions;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace MicroMob.Tests;

public class VehicleServicesTests
{
    [Fact]
    public async Task VehicleService_CreateAsync_RejectsDuplicateNormalizedSerialCode()
    {
        var repository = Substitute.For<IVehicleRepository>();
        repository.ExistsBySerialCodeAsync("SCT-001").Returns(true);
        var service = new VehicleService(repository, NullLogger<VehicleService>.Instance);

        var act = () => service.CreateAsync(new CreateVehicleRequest(VehicleType.Scooter, "Xiaomi", " sct-001 ", true, 80));

        await act.Should().ThrowAsync<ConflictException>();
        await repository.DidNotReceive().AddAsync(Arg.Any<Vehicle>());
    }

    [Fact]
    public async Task VehicleService_CreateAsync_AddsValidVehicleAndReturnsResponse()
    {
        var repository = Substitute.For<IVehicleRepository>();
        var service = new VehicleService(repository, NullLogger<VehicleService>.Instance);

        var result = await service.CreateAsync(new CreateVehicleRequest(VehicleType.Scooter, " Xiaomi ", " sct-001 ", true, 80));

        result.Category.Should().Be(VehicleType.Scooter);
        result.Model.Should().Be("Xiaomi");
        result.SerialCode.Should().Be("SCT-001");
        result.IsElectric.Should().BeTrue();
        result.BatteryLevel.Should().Be(80);
        result.Status.Should().Be(VehicleStatus.Available);
        await repository.Received(1).AddAsync(Arg.Is<Vehicle>(v => v.SerialCode == "SCT-001"));
    }

    [Fact]
    public async Task VehicleService_GetAllAsync_PassesPaginationAndFiltersToRepository()
    {
        var repository = Substitute.For<IVehicleRepository>();
        var pagination = new PaginationRequest(1, 5);
        var vehicles = new[] { new Vehicle(VehicleType.Scooter, "Xiaomi", "SCT-001", true, 90) };
        repository.GetAllAsync(pagination, VehicleType.Scooter, VehicleStatus.Available, true)
            .Returns(((IReadOnlyCollection<Vehicle>)vehicles, 1));
        var service = new VehicleService(repository, NullLogger<VehicleService>.Instance);

        var result = await service.GetAllAsync(pagination, VehicleType.Scooter, VehicleStatus.Available, true);

        result.Items.Should().HaveCount(1);
        result.Items.First().SerialCode.Should().Be("SCT-001");
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(5);
        result.TotalCount.Should().Be(1);
        result.TotalPages.Should().Be(1);
        result.HasPrevious.Should().BeFalse();
        result.HasNext.Should().BeFalse();
        await repository.Received(1).GetAllAsync(pagination, VehicleType.Scooter, VehicleStatus.Available, true);
    }

    [Fact]
    public async Task VehicleService_GetAllAsync_UsesDefaultPaginationWhenNull()
    {
        var repository = Substitute.For<IVehicleRepository>();
        repository.GetAllAsync(Arg.Any<PaginationRequest>(), null, null, null)
            .Returns(((IReadOnlyCollection<Vehicle>)Array.Empty<Vehicle>(), 0));
        var service = new VehicleService(repository, NullLogger<VehicleService>.Instance);

        var result = await service.GetAllAsync();

        result.Items.Should().BeEmpty();
        result.Page.Should().Be(PaginationRequest.DefaultPage);
        result.PageSize.Should().Be(PaginationRequest.DefaultPageSize);
        result.TotalCount.Should().Be(0);
        result.TotalPages.Should().Be(0);
    }

    [Fact]
    public async Task VehicleService_GetByIdAsync_ThrowsWhenMissing()
    {
        var repository = Substitute.For<IVehicleRepository>();
        repository.GetByIdAsync(10).Returns((Vehicle?)null);
        var service = new VehicleService(repository, NullLogger<VehicleService>.Instance);

        await FluentActions.Invoking(() => service.GetByIdAsync(10))
            .Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task VehicleService_UpdateAsync_UpdatesExistingVehicle()
    {
        var repository = Substitute.For<IVehicleRepository>();
        var vehicle = new Vehicle(VehicleType.Bicycle, "Caloi", "BK-001", false);
        repository.GetByIdAsync(1).Returns(vehicle);
        var service = new VehicleService(repository, NullLogger<VehicleService>.Instance);

        var result = await service.UpdateAsync(1, new UpdateVehicleRequest(VehicleType.Scooter, "Xiaomi", "sct-002", true, 95));

        result.Category.Should().Be(VehicleType.Scooter);
        result.SerialCode.Should().Be("SCT-002");
        result.BatteryLevel.Should().Be(95);
        await repository.Received(1).UpdateAsync(vehicle);
    }

    [Fact]
    public async Task VehicleService_ChangeStatusAsync_ChangesStatusAndPersists()
    {
        var repository = Substitute.For<IVehicleRepository>();
        var vehicle = new Vehicle(VehicleType.Bicycle, "Caloi", "BK-001", false);
        repository.GetByIdAsync(1).Returns(vehicle);
        var service = new VehicleService(repository, NullLogger<VehicleService>.Instance);

        var result = await service.ChangeStatusAsync(1, new UpdateVehicleStatusRequest(VehicleStatus.Maintenance));

        result.Status.Should().Be(VehicleStatus.Maintenance);
        await repository.Received(1).UpdateAsync(vehicle);
    }

    [Fact]
    public async Task VehicleService_DeleteAsync_DeactivatesExistingVehicle()
    {
        var repository = Substitute.For<IVehicleRepository>();
        var vehicle = new Vehicle(VehicleType.Bicycle, "Caloi", "BK-001", false);
        repository.GetByIdAsync(1).Returns(vehicle);
        var service = new VehicleService(repository, NullLogger<VehicleService>.Instance);

        await service.DeleteAsync(1);

        vehicle.IsActive.Should().BeFalse();
        await repository.Received(1).UpdateAsync(vehicle);
    }

    [Fact]
    public async Task SpaceService_OccupyAsync_ThrowsNotFoundWhenVehicleDoesNotExist()
    {
        var spaceRepository = Substitute.For<ISpaceRepository>();
        var stationRepository = Substitute.For<IStationRepository>();
        var vehicleRepository = Substitute.For<IVehicleRepository>();
        var space = new Space(1, "A-01", SpaceType.Shared, null, false);
        spaceRepository.GetByIdAsync(1).Returns(space);
        vehicleRepository.GetByIdAsync(99).Returns((Vehicle?)null);
        var service = new SpaceService(spaceRepository, stationRepository, vehicleRepository, NullLogger<SpaceService>.Instance);

        await FluentActions.Invoking(() => service.OccupyAsync(1, new OccupySpaceRequest(99)))
            .Should().ThrowAsync<NotFoundException>();
        await spaceRepository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }
}
