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

public class CoreBehaviorTests
{
    [Fact]
    public void Address_Create_NormalizesAddressFields()
    {
        var address = Address.Create(
            " Rua das Flores ",
            " 12 ",
            " Centro ",
            " Curitiba ",
            " pr ",
            "80000-123",
            " Bloco A ");

        address.Street.Should().Be("Rua das Flores");
        address.Number.Should().Be("12");
        address.Neighborhood.Should().Be("Centro");
        address.City.Should().Be("Curitiba");
        address.State.Should().Be("PR");
        address.ZipCode.Should().Be("80000123");
        address.FormattedZipCode.Should().Be("80000-123");
        address.Complement.Should().Be("Bloco A");
    }

    [Fact]
    public void Address_Create_RejectsInvalidState()
    {
        var act = () => Address.Create("Rua A", "1", "Centro", "Curitiba", "XX", "80000123");

        act.Should().Throw<ArgumentException>().WithParameterName("state");
    }

    [Fact]
    public void Space_Constructor_NormalizesCodeAndStartsAvailable()
    {
        var space = new Space(1, " a-01 ", SpaceType.Shared, null, hasChargingPoint: false);

        space.Code.Should().Be("A-01");
        space.SpaceType.Should().Be(SpaceType.Shared);
        space.AllowedVehicleType.Should().BeNull();
        space.IsActive.Should().BeTrue();
        space.IsOccupied.Should().BeFalse();
        space.ParkedVehicleId.Should().BeNull();
        space.ParkedVehicle.Should().BeNull();
    }

    [Fact]
    public void Space_OccupyAndRelease_UpdatesOccupancyAndVehicleLink()
    {
        var space = new Space(1, "A-01", SpaceType.Shared, null, hasChargingPoint: false);
        var scooter = new Vehicle(VehicleType.Scooter, "Urban Kick", "SCT-001", isElectric: false);

        space.Occupy(scooter);

        space.IsOccupied.Should().BeTrue();
        space.ParkedVehicle.Should().BeSameAs(scooter);
        scooter.CurrentSpace.Should().BeSameAs(space);

        space.Release();

        space.IsOccupied.Should().BeFalse();
        space.ParkedVehicle.Should().BeNull();
        space.ParkedVehicleId.Should().BeNull();
        scooter.CurrentSpace.Should().BeNull();
    }

    [Fact]
    public void Space_Occupy_RejectsElectricVehicleWithoutChargingPoint()
    {
        var space = new Space(1, "A-01", SpaceType.Shared, null, hasChargingPoint: false);
        var electricScooter = new Vehicle(VehicleType.Scooter, "Xiaomi M365", "SCT-E01", isElectric: true, batteryLevel: 85);

        var act = () => space.Occupy(electricScooter);

        act.Should().Throw<SpaceException>().WithMessage("*ponto de recarga*");
        space.IsOccupied.Should().BeFalse();
        space.ParkedVehicle.Should().BeNull();
        electricScooter.CurrentSpace.Should().BeNull();
    }

    [Fact]
    public async Task SpaceService_OccupyAsync_WhenSpaceDoesNotExist_ThrowsWithoutUpdating()
    {
        var spaceRepository = Substitute.For<ISpaceRepository>();
        var stationRepository = Substitute.For<IStationRepository>();
        var vehicleRepository = Substitute.For<IVehicleRepository>();
        const long id = 99;
        spaceRepository.GetByIdAsync(id).Returns((Space?)null);
        var service = new SpaceService(spaceRepository, stationRepository, vehicleRepository, NullLogger<SpaceService>.Instance);

        var act = () => service.OccupyAsync(id, new OccupySpaceRequest(1));

        await act.Should().ThrowAsync<NotFoundException>();
        await spaceRepository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task SpaceService_OccupyAsync_OccupiesAndPersistsSpace()
    {
        var spaceRepository = Substitute.For<ISpaceRepository>();
        var stationRepository = Substitute.For<IStationRepository>();
        var vehicleRepository = Substitute.For<IVehicleRepository>();
        var space = new Space(1, "A-01", SpaceType.Shared, null, hasChargingPoint: false);
        var vehicle = new Vehicle(VehicleType.Scooter, "Urban Kick", "SCT-001", isElectric: false);
        spaceRepository.GetByIdAsync(space.Id).Returns(space);
        vehicleRepository.GetByIdAsync(10).Returns(vehicle);
        var service = new SpaceService(spaceRepository, stationRepository, vehicleRepository, NullLogger<SpaceService>.Instance);

        var result = await service.OccupyAsync(space.Id, new OccupySpaceRequest(10));

        result.Should().NotBeNull();
        result.IsOccupied.Should().BeTrue();
        result.ParkedVehicle.Should().NotBeNull();
        result.ParkedVehicle!.SerialCode.Should().Be("SCT-001");
        await spaceRepository.Received(1).UpdateAsync(space);
    }
}
