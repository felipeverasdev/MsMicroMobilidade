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
        var space = new Space(1, " a-01 ", VehicleType.Shared, hasChargingPoint: false);

        space.Code.Should().Be("A-01");
        space.IsActive.Should().BeTrue();
        space.IsOccupied.Should().BeFalse();
        space.CurrentVehicleType.Should().BeNull();
    }

    [Fact]
    public void Space_OccupyAndRelease_UpdatesOccupancy()
    {
        var space = new Space(1, "A-01", VehicleType.Shared, hasChargingPoint: false);

        space.Occupy(VehicleType.Scooter);

        space.IsOccupied.Should().BeTrue();
        space.CurrentVehicleType.Should().Be(VehicleType.Scooter);

        space.Release();

        space.IsOccupied.Should().BeFalse();
        space.CurrentVehicleType.Should().BeNull();
    }

    [Fact]
    public void Space_Occupy_RejectsElectricVehicleWithoutChargingPoint()
    {
        var space = new Space(1, "A-01", VehicleType.Shared, hasChargingPoint: false);

        var act = () => space.Occupy(VehicleType.Electric);

        act.Should().Throw<SpaceException>().WithMessage("*ponto de recarga*");
        space.IsOccupied.Should().BeFalse();
        space.CurrentVehicleType.Should().BeNull();
    }

    [Fact]
    public async Task OccupySpaceService_ExecuteAsync_WhenSpaceDoesNotExist_ThrowsWithoutUpdating()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var id = Guid.NewGuid();
        repository.GetByIdAsync(id).Returns((Space?)null);
        var service = new OccupySpaceService(repository, NullLogger<OccupySpaceService>.Instance);

        var act = () => service.ExecuteAsync(id, new OccupySpaceRequest(VehicleType.Scooter));

        await act.Should().ThrowAsync<NotFoundException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task OccupySpaceService_ExecuteAsync_OccupiesAndPersistsSpace()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var space = new Space(1, "A-01", VehicleType.Shared, hasChargingPoint: false);
        repository.GetByIdAsync(space.Id).Returns(space);
        var service = new OccupySpaceService(repository, NullLogger<OccupySpaceService>.Instance);

        var result = await service.ExecuteAsync(space.Id, new OccupySpaceRequest(VehicleType.Scooter));

        result.Should().NotBeNull();
        result!.IsOccupied.Should().BeTrue();
        result.CurrentVehicleType.Should().Be(VehicleType.Scooter);
        await repository.Received(1).UpdateAsync(space);
    }
}
