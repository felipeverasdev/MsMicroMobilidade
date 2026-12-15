using FluentAssertions;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Models.Exceptions;

namespace MicroMob.Tests;

public class VehicleDomainTests
{
    [Fact]
    public void Vehicle_Constructor_NormalizesFieldsAndStartsAvailable()
    {
        var vehicle = new Vehicle(VehicleType.Scooter, " Xiaomi M365 ", " sct-001 ", isElectric: true, batteryLevel: 90);

        vehicle.Category.Should().Be(VehicleType.Scooter);
        vehicle.Model.Should().Be("Xiaomi M365");
        vehicle.SerialCode.Should().Be("SCT-001");
        vehicle.IsElectric.Should().BeTrue();
        vehicle.BatteryLevel.Should().Be(90);
        vehicle.Status.Should().Be(VehicleStatus.Available);
        vehicle.IsActive.Should().BeTrue();
        vehicle.CurrentSpace.Should().BeNull();
    }

    [Theory]
    [InlineData((VehicleType)0)]
    [InlineData((VehicleType)99)]
    public void Vehicle_Constructor_RejectsInvalidCategory(VehicleType category)
    {
        var act = () => new Vehicle(category, "Caloi 10", "BK-001", false);

        act.Should().Throw<VehicleException>().Which.ParamName.Should().Be("category");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Vehicle_Constructor_RejectsBlankModel(string? model)
    {
        var act = () => new Vehicle(VehicleType.Bicycle, model!, "BK-001", false);

        act.Should().Throw<VehicleException>().Which.ParamName.Should().Be("model");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Vehicle_Constructor_RejectsBlankSerialCode(string? serialCode)
    {
        var act = () => new Vehicle(VehicleType.Bicycle, "Caloi 10", serialCode!, false);

        act.Should().Throw<VehicleException>().Which.ParamName.Should().Be("serialCode");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-1)]
    [InlineData(101)]
    public void Vehicle_Constructor_RejectsInvalidBatteryLevelForElectricVehicle(int? batteryLevel)
    {
        var act = () => new Vehicle(VehicleType.Scooter, "Xiaomi M365", "SCT-001", isElectric: true, batteryLevel: batteryLevel);

        act.Should().Throw<VehicleException>().Which.ParamName.Should().Be("batteryLevel");
    }

    [Fact]
    public void Vehicle_Constructor_RejectsBatteryLevelForNonElectricVehicle()
    {
        var act = () => new Vehicle(VehicleType.Bicycle, "Caloi 10", "BK-001", isElectric: false, batteryLevel: 50);

        act.Should().Throw<VehicleException>().Which.ParamName.Should().Be("batteryLevel");
    }

    [Fact]
    public void Vehicle_UpdateDetails_UpdatesPropertiesWhenNotParked()
    {
        var vehicle = new Vehicle(VehicleType.Bicycle, "Caloi 10", "BK-001", false);

        vehicle.UpdateDetails(VehicleType.Scooter, " Xiaomi Pro ", " sct-002 ", true, 75);

        vehicle.Category.Should().Be(VehicleType.Scooter);
        vehicle.Model.Should().Be("Xiaomi Pro");
        vehicle.SerialCode.Should().Be("SCT-002");
        vehicle.IsElectric.Should().BeTrue();
        vehicle.BatteryLevel.Should().Be(75);
    }

    [Fact]
    public void Vehicle_UpdateDetails_RejectsParkedVehicle()
    {
        var space = new Space(1, "A-01", SpaceType.Shared, null, false);
        var vehicle = new Vehicle(VehicleType.Bicycle, "Caloi 10", "BK-001", false);
        space.Occupy(vehicle);

        var act = () => vehicle.UpdateDetails(VehicleType.Scooter, "Xiaomi", "SCT-001", false);

        act.Should().Throw<VehicleException>().WithMessage("*estacionado em uma vaga*");
    }

    [Fact]
    public void Vehicle_ChangeStatus_UpdatesStatusAndRejectsInUseWhileParked()
    {
        var space = new Space(1, "A-01", SpaceType.Shared, null, false);
        var vehicle = new Vehicle(VehicleType.Bicycle, "Caloi 10", "BK-001", false);
        space.Occupy(vehicle);

        var inUseWhileParked = () => vehicle.ChangeStatus(VehicleStatus.InUse);
        inUseWhileParked.Should().Throw<VehicleException>().WithMessage("*estacionado em uma vaga*");

        vehicle.ChangeStatus(VehicleStatus.Reserved);
        vehicle.Status.Should().Be(VehicleStatus.Reserved);

        space.Release();
        vehicle.ChangeStatus(VehicleStatus.InUse);
        vehicle.Status.Should().Be(VehicleStatus.InUse);
    }

    [Fact]
    public void Vehicle_Deactivate_RejectsParkedOrInUseVehicle()
    {
        var space = new Space(1, "A-01", SpaceType.Shared, null, false);
        var vehicle = new Vehicle(VehicleType.Bicycle, "Caloi 10", "BK-001", false);
        space.Occupy(vehicle);

        FluentActions.Invoking(() => vehicle.Deactivate())
            .Should().Throw<VehicleException>().WithMessage("*estacionado em uma vaga*");

        space.Release();
        vehicle.ChangeStatus(VehicleStatus.InUse);

        FluentActions.Invoking(() => vehicle.Deactivate())
            .Should().Throw<VehicleException>().WithMessage("*em uso*");

        vehicle.ChangeStatus(VehicleStatus.Available);
        vehicle.Deactivate();
        vehicle.IsActive.Should().BeFalse();
    }
}
