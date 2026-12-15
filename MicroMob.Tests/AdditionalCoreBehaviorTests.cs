using FluentAssertions;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;

namespace MicroMob.Tests;

public class AdditionalCoreBehaviorTests
{
    [Fact]
    public void Station_Constructor_AcceptsConfiguredOperatingHours()
    {
        var station = new Station(
            1,
            "Central",
            ValidAddress(),
            2,
            is24Hours: false,
            new TimeOnly(8, 0),
            new TimeOnly(18, 0),
            StationStatus.Active);

        station.Is24Hours.Should().BeFalse();
        station.OpeningTime.Should().Be(new TimeOnly(8, 0));
        station.ClosingTime.Should().Be(new TimeOnly(18, 0));
    }

    [Fact]
    public void Station_UpdateDetails_ClearsOperatingHoursWhenChangedToTwentyFourHours()
    {
        var station = NewStation();

        station.UpdateDetails("Central", ValidAddress(), 2, true, new TimeOnly(8, 0), new TimeOnly(18, 0));

        station.Is24Hours.Should().BeTrue();
        station.OpeningTime.Should().BeNull();
        station.ClosingTime.Should().BeNull();
    }

    [Fact]
    public void Station_ChangeStatus_AllowsDeactivationWhenNoActiveSpaceIsOccupied()
    {
        var station = NewStation();
        station.AddSpace(new Space(1, "A-01", SpaceType.Shared, null, false));

        station.ChangeStatus(StationStatus.Inactive);

        station.Status.Should().Be(StationStatus.Inactive);
    }

    [Fact]
    public void Station_ChangeStatus_IgnoresInactiveSpaces()
    {
        var station = NewStation();
        var space = new Space(1, "A-01", SpaceType.Shared, null, false);
        station.AddSpace(space);
        space.Deactivate();

        station.ChangeStatus(StationStatus.Inactive);

        station.Status.Should().Be(StationStatus.Inactive);
    }

    [Fact]
    public void AddressMappings_ToResponse_PreservesEveryAddressField()
    {
        var address = Address.Create("Rua A", "1", "Centro", "Curitiba", "PR", "80000123", "Bloco B");

        var response = address.ToResponse();

        response.Street.Should().Be("Rua A");
        response.Number.Should().Be("1");
        response.Neighborhood.Should().Be("Centro");
        response.City.Should().Be("Curitiba");
        response.State.Should().Be("PR");
        response.ZipCode.Should().Be("80000123");
        response.Complement.Should().Be("Bloco B");
    }

    [Fact]
    public void SpaceMappings_ToResponse_PreservesEverySpaceField()
    {
        var space = new Space(5, "A-01", SpaceType.Normal, VehicleType.Bicycle, true);

        var response = space.ToResponse();

        response.Id.Should().Be(space.Id);
        response.StationId.Should().Be(5);
        response.Code.Should().Be("A-01");
        response.SpaceType.Should().Be(SpaceType.Normal);
        response.AllowedVehicleType.Should().Be(VehicleType.Bicycle);
        response.HasChargingPoint.Should().BeTrue();
        response.IsOccupied.Should().BeFalse();
        response.ParkedVehicleId.Should().BeNull();
        response.ParkedVehicle.Should().BeNull();
        response.CreatedAt.Should().Be(space.CreatedAt);
        response.UpdatedAt.Should().Be(space.UpdatedAt);
    }

    [Fact]
    public void StationMappings_ToResponse_PreservesStationAndSpaceCounts()
    {
        var station = NewStation();
        var space = new Space(1, "A-01", SpaceType.Shared, null, false);
        var scooter = new Vehicle(VehicleType.Scooter, "Urban", "SCT-01", false);
        station.AddSpace(space);
        space.Occupy(scooter);

        var response = station.ToResponse();

        response.Name.Should().Be("Central");
        response.Address.Street.Should().Be("Rua A");
        response.ReferencePoint.Should().Be("Entrada");
        response.TotalCapacity.Should().Be(2);
        response.RegisteredSpacesCount.Should().Be(1);
        response.AvailableSpacesCount.Should().Be(0);
        response.Is24Hours.Should().BeTrue();
        response.OpeningTime.Should().BeNull();
        response.ClosingTime.Should().BeNull();
        response.Status.Should().Be(StationStatus.Active);
        response.CreatedAt.Should().Be(station.CreatedAt);
        response.UpdatedAt.Should().Be(station.UpdatedAt);
    }

    [Fact]
    public void ExceptionTypes_PreserveConstructorArgumentsForDomainExceptions()
    {
        var inner = new InvalidOperationException("inner");
        var spaceDefault = new SpaceException();
        var stationDefault = new StationException();
        var vehicleDefault = new VehicleException();
        var spaceMessage = new SpaceException("space message");
        var stationMessage = new StationException("station message");
        var vehicleMessage = new VehicleException("vehicle message");
        var spaceParameter = new SpaceException("space parameter", "code");
        var stationParameter = new StationException("station parameter", "name");
        var vehicleParameter = new VehicleException("vehicle parameter", "serialCode");
        var spaceInner = new SpaceException("space inner", inner);
        var stationInner = new StationException("station inner", inner);
        var vehicleInner = new VehicleException("vehicle inner", inner);

        spaceDefault.ParamName.Should().BeNull();
        stationDefault.ParamName.Should().BeNull();
        vehicleDefault.ParamName.Should().BeNull();
        spaceMessage.Message.Should().Be("space message");
        stationMessage.Message.Should().Be("station message");
        vehicleMessage.Message.Should().Be("vehicle message");
        spaceParameter.ParamName.Should().Be("code");
        stationParameter.ParamName.Should().Be("name");
        vehicleParameter.ParamName.Should().Be("serialCode");
        spaceInner.InnerException.Should().BeSameAs(inner);
        stationInner.InnerException.Should().BeSameAs(inner);
        vehicleInner.InnerException.Should().BeSameAs(inner);
    }

    private static Address ValidAddress() => Address.Create("Rua A", "1", "Centro", "Curitiba", "PR", "80000123");

    private static Station NewStation() =>
        new(1, "Central", ValidAddress(), 2, true, null, null, StationStatus.Active, "Entrada");
}
