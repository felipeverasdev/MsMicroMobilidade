using FluentAssertions;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Models.Exceptions;

namespace MicroMob.Tests;

public class DomainBehaviorTests
{
    [Theory]
    [InlineData("", "street")]
    [InlineData("   ", "street")]
    [InlineData("", "number")]
    [InlineData(" ", "number")]
    [InlineData("", "neighborhood")]
    [InlineData(" ", "neighborhood")]
    [InlineData("", "city")]
    [InlineData(" ", "city")]
    public void Address_Create_RejectsRequiredBlankFields(string value, string parameterName)
    {
        var act = () => Address.Create(
            parameterName == "street" ? value : "Rua A",
            parameterName == "number" ? value : "1",
            parameterName == "neighborhood" ? value : "Centro",
            parameterName == "city" ? value : "Curitiba",
            "PR",
            "80000123");

        act.Should().Throw<ArgumentException>().WithParameterName(parameterName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("XX")]
    [InlineData("PRX")]
    public void Address_Create_RejectsInvalidState(string? state)
    {
        var act = () => Address.Create("Rua A", "1", "Centro", "Curitiba", state!, "80000123");

        act.Should().Throw<ArgumentException>().WithParameterName("state");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1234567")]
    [InlineData("123456789")]
    public void Address_Create_RejectsZipCodeWithOtherThanEightDigits(string? zipCode)
    {
        var act = () => Address.Create("Rua A", "1", "Centro", "Curitiba", "PR", zipCode!);

        act.Should().Throw<ArgumentException>().WithParameterName("zipCode");
    }

    [Fact]
    public void Address_Create_TrimsFieldsAndTreatsBlankComplementAsNull()
    {
        var address = Address.Create(" Rua A ", " S/N ", " Centro ", " Curitiba ", " pr ", "80.000-123", "  ");

        address.Street.Should().Be("Rua A");
        address.Number.Should().Be("S/N");
        address.Neighborhood.Should().Be("Centro");
        address.City.Should().Be("Curitiba");
        address.State.Should().Be("PR");
        address.ZipCode.Should().Be("80000123");
        address.Complement.Should().BeNull();
        address.ToString().Should().Be("Rua A, S/N, Centro, Curitiba - PR - 80000-123");
    }

    [Fact]
    public void Address_ToString_IncludesComplementWhenProvided()
    {
        var address = Address.Create("Rua A", "1", "Centro", "Curitiba", "PR", "80000123", "Bloco B");

        address.ToString().Should().Be("Rua A, 1 - Bloco B, Centro, Curitiba - PR - 80000-123");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Space_Constructor_RejectsInvalidStationId(long stationId)
    {
        var act = () => new Space(stationId, "A-01", SpaceType.Shared, null, false);

        act.Should().Throw<SpaceException>().Which.ParamName.Should().Be("stationId");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Space_Constructor_RejectsBlankCode(string? code)
    {
        var act = () => new Space(1, code!, SpaceType.Shared, null, false);

        act.Should().Throw<SpaceException>().Which.ParamName.Should().Be("code");
    }

    [Theory]
    [InlineData((SpaceType)0)]
    [InlineData((SpaceType)99)]
    public void Space_Constructor_RejectsUndefinedSpaceType(SpaceType spaceType)
    {
        var act = () => new Space(1, "A-01", spaceType, null, false);

        act.Should().Throw<SpaceException>().Which.ParamName.Should().Be("spaceType");
    }

    [Theory]
    [InlineData(null)]
    [InlineData((VehicleType)0)]
    [InlineData((VehicleType)99)]
    public void Space_Constructor_RejectsInvalidAllowedVehicleTypeForNormalSpace(VehicleType? vehicleType)
    {
        var act = () => new Space(1, "A-01", SpaceType.Normal, vehicleType, false);

        act.Should().Throw<SpaceException>().Which.ParamName.Should().Be("allowedVehicleType");
    }

    [Fact]
    public void Space_Constructor_NormalizesAllowedVehicleTypeToNullForSharedSpace()
    {
        var space = new Space(1, "A-01", SpaceType.Shared, VehicleType.Bicycle, false);

        space.SpaceType.Should().Be(SpaceType.Shared);
        space.AllowedVehicleType.Should().BeNull();
    }

    [Fact]
    public void Space_Occupy_RejectsNullVehicle()
    {
        var space = NewSpace();

        var act = () => space.Occupy(null!);

        act.Should().Throw<SpaceException>().Which.ParamName.Should().Be("vehicle");
        space.IsOccupied.Should().BeFalse();
    }

    [Fact]
    public void Space_Occupy_RejectsAlreadyOccupiedSpace()
    {
        var space = NewSpace();
        var first = NewVehicle(serialCode: "SCT-001");
        var second = NewVehicle(serialCode: "SCT-002");
        space.Occupy(first);

        var act = () => space.Occupy(second);

        act.Should().Throw<SpaceException>().WithMessage("*já está ocupada*");
        space.ParkedVehicle.Should().BeSameAs(first);
    }

    [Fact]
    public void Space_Occupy_RejectsVehicleAlreadyParkedElsewhere()
    {
        var firstSpace = NewSpace("A-01");
        var secondSpace = NewSpace("A-02");
        var vehicle = NewVehicle();
        firstSpace.Occupy(vehicle);

        var act = () => secondSpace.Occupy(vehicle);

        act.Should().Throw<SpaceException>().WithMessage("*já está estacionado*");
        secondSpace.IsOccupied.Should().BeFalse();
    }

    [Fact]
    public void Space_Occupy_RejectsIncompatibleVehicleCategoryOnNormalSpace()
    {
        var space = new Space(1, "A-01", SpaceType.Normal, VehicleType.Bicycle, false);
        var scooter = NewVehicle(category: VehicleType.Scooter);

        var act = () => space.Occupy(scooter);

        act.Should().Throw<SpaceException>().WithMessage("*apenas 'Bicycle'*");
        space.IsOccupied.Should().BeFalse();
    }

    [Fact]
    public void Space_Occupy_AllowsElectricVehicleWithChargingPoint()
    {
        var space = new Space(1, "A-01", SpaceType.Normal, VehicleType.Scooter, true);
        var electricScooter = NewVehicle(category: VehicleType.Scooter, isElectric: true, batteryLevel: 80);

        space.Occupy(electricScooter);

        space.IsOccupied.Should().BeTrue();
        space.ParkedVehicle.Should().BeSameAs(electricScooter);
        electricScooter.CurrentSpace.Should().BeSameAs(space);
    }

    [Fact]
    public void Space_Occupy_RejectsInactiveSpace()
    {
        var space = NewSpace();
        space.Deactivate();

        var act = () => space.Occupy(NewVehicle());

        act.Should().Throw<SpaceException>().WithMessage("*não está ativa*");
    }

    [Fact]
    public void Space_Occupy_RejectsInactiveVehicle()
    {
        var space = NewSpace();
        var vehicle = NewVehicle();
        vehicle.Deactivate();

        var act = () => space.Occupy(vehicle);

        act.Should().Throw<SpaceException>().WithMessage("*não está ativo*");
    }

    [Theory]
    [InlineData(StationStatus.Inactive, true)]
    [InlineData(StationStatus.Maintenance, false)]
    public void Space_Occupy_RejectsInactiveOrMaintenanceStation(StationStatus status, bool deactivate)
    {
        var station = NewStation(status: status);
        if (deactivate)
            station.Deactivate();
        var space = NewSpace();
        typeof(Space).GetProperty(nameof(Space.Station))!.SetValue(space, station);

        var act = () => space.Occupy(NewVehicle());

        act.Should().Throw<SpaceException>().WithMessage("*estação não está ativa*");
    }

    [Fact]
    public void Space_Release_WhenAlreadyAvailable_IsNoOp()
    {
        var space = NewSpace();
        var updatedAt = space.UpdatedAt;

        space.Release();

        space.IsOccupied.Should().BeFalse();
        space.ParkedVehicle.Should().BeNull();
        space.UpdatedAt.Should().Be(updatedAt);
    }

    [Fact]
    public void Space_UpdateDetails_UpdatesAndNormalizesProperties()
    {
        var space = NewSpace();

        space.UpdateDetails(" b-02 ", SpaceType.Normal, VehicleType.Bicycle, true);

        space.Code.Should().Be("B-02");
        space.SpaceType.Should().Be(SpaceType.Normal);
        space.AllowedVehicleType.Should().Be(VehicleType.Bicycle);
        space.HasChargingPoint.Should().BeTrue();
    }

    [Fact]
    public void Space_UpdateDetails_RejectsOccupiedSpace()
    {
        var space = NewSpace();
        space.Occupy(NewVehicle());

        var act = () => space.UpdateDetails("B-02", SpaceType.Shared, null, false);

        act.Should().Throw<SpaceException>().WithMessage("*enquanto ela estiver ocupada*");
    }

    [Fact]
    public void Space_UpdateDetails_RejectsInactiveSpace()
    {
        var space = NewSpace();
        space.Deactivate();

        var act = () => space.UpdateDetails("B-02", SpaceType.Shared, null, false);

        act.Should().Throw<SpaceException>().WithMessage("*vaga excluída*");
    }

    [Fact]
    public void Space_Deactivate_RejectsOccupiedSpace()
    {
        var space = NewSpace();
        space.Occupy(NewVehicle());

        var act = () => space.Deactivate();

        act.Should().Throw<SpaceException>().WithMessage("*enquanto ela estiver ocupada*");
        space.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Space_Deactivate_MarksSpaceInactiveAndIsIdempotent()
    {
        var space = NewSpace();

        space.Deactivate();
        space.Deactivate();

        space.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Station_Constructor_NormalizesFieldsAndIgnoresHoursWhenOpenAllDay()
    {
        var station = NewStation(is24Hours: true, openingTime: new TimeOnly(8, 0), closingTime: new TimeOnly(18, 0), referencePoint: " Shopping ");

        station.Name.Should().Be("Estação Central");
        station.Is24Hours.Should().BeTrue();
        station.OpeningTime.Should().BeNull();
        station.ClosingTime.Should().BeNull();
        station.ReferencePoint.Should().Be("Shopping");
        station.Status.Should().Be(StationStatus.Active);
        station.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Station_Constructor_BlankReferencePointBecomesNull()
    {
        NewStation(referencePoint: "  ").ReferencePoint.Should().BeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Station_Constructor_RejectsNonPositiveUserId(long userId)
    {
        var act = () => new Station(userId, "Central", ValidAddress(), 2, true, null, null, StationStatus.Active);

        act.Should().Throw<StationException>().Which.ParamName.Should().Be("userId");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Station_Constructor_RejectsBlankName(string? name)
    {
        var act = () => new Station(1, name!, ValidAddress(), 2, true, null, null, StationStatus.Active);

        act.Should().Throw<StationException>().Which.ParamName.Should().Be("name");
    }

    [Fact]
    public void Station_Constructor_RejectsNullAddress()
    {
        var act = () => new Station(1, "Central", null!, 2, true, null, null, StationStatus.Active);

        act.Should().Throw<StationException>().Which.ParamName.Should().Be("address");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Station_Constructor_RejectsNonPositiveCapacity(int capacity)
    {
        var act = () => new Station(1, "Central", ValidAddress(), capacity, true, null, null, StationStatus.Active);

        act.Should().Throw<StationException>().Which.ParamName.Should().Be("totalCapacity");
    }

    [Fact]
    public void Station_Constructor_RequiresBothHoursWhenNotOpenAllDay()
    {
        var missingOpening = () => new Station(1, "Central", ValidAddress(), 2, false, null, new TimeOnly(18, 0), StationStatus.Active);
        var missingClosing = () => new Station(1, "Central", ValidAddress(), 2, false, new TimeOnly(8, 0), null, StationStatus.Active);

        missingOpening.Should().Throw<StationException>();
        missingClosing.Should().Throw<StationException>();
    }

    [Fact]
    public void Station_Constructor_RejectsEqualOpeningAndClosingTimes()
    {
        var act = () => new Station(1, "Central", ValidAddress(), 2, false, new TimeOnly(8, 0), new TimeOnly(8, 0), StationStatus.Active);

        act.Should().Throw<StationException>();
    }

    [Theory]
    [InlineData(StationStatus.None)]
    [InlineData((StationStatus)99)]
    public void Station_Constructor_RejectsInvalidStatus(StationStatus status)
    {
        var act = () => new Station(1, "Central", ValidAddress(), 2, true, null, null, status);

        act.Should().Throw<StationException>().Which.ParamName.Should().Be("status");
    }

    [Fact]
    public void Station_AddSpace_TracksRegisteredAndAvailableSpaces()
    {
        var station = NewStation(capacity: 3);
        var available = NewSpace("A-01");
        var occupied = NewSpace("A-02");
        occupied.Occupy(NewVehicle());
        var inactive = NewSpace("A-03");
        inactive.Deactivate();

        station.AddSpace(available);
        station.AddSpace(occupied);
        station.AddSpace(inactive);

        station.Spaces.Should().HaveCount(3);
        station.RegisteredSpacesCount.Should().Be(2);
        station.AvailableSpacesCount.Should().Be(1);
    }

    [Fact]
    public void Station_AddSpace_RejectsNull()
    {
        var act = () => NewStation().AddSpace(null!);

        act.Should().Throw<StationException>().Which.ParamName.Should().Be("space");
    }

    [Theory]
    [InlineData(StationStatus.Maintenance, false)]
    [InlineData(StationStatus.Active, true)]
    public void Station_AddSpace_RejectsMaintenanceOrInactiveStation(StationStatus status, bool deactivate)
    {
        var station = NewStation(status: status);
        if (deactivate)
            station.Deactivate();

        var act = () => station.AddSpace(NewSpace());

        act.Should().Throw<StationException>();
    }

    [Fact]
    public void Station_AddSpace_RejectsCapacityOverflow()
    {
        var station = NewStation(capacity: 1);
        station.AddSpace(NewSpace());

        var act = () => station.AddSpace(NewSpace("A-02"));

        act.Should().Throw<StationException>().WithMessage("*capacidade máxima*");
    }

    [Fact]
    public void Station_UpdateDetails_UpdatesDetailsAndAllowsCapacityEqualToRegisteredCount()
    {
        var station = NewStation(capacity: 2);
        station.AddSpace(NewSpace());

        station.UpdateDetails(" New name ", ValidAddress(), 1, false, new TimeOnly(7, 0), new TimeOnly(19, 0), " New point ");

        station.Name.Should().Be("New name");
        station.TotalCapacity.Should().Be(1);
        station.Is24Hours.Should().BeFalse();
        station.OpeningTime.Should().Be(new TimeOnly(7, 0));
        station.ClosingTime.Should().Be(new TimeOnly(19, 0));
        station.ReferencePoint.Should().Be("New point");
    }

    [Fact]
    public void Station_UpdateDetails_RejectsCapacityBelowRegisteredSpaceCount()
    {
        var station = NewStation(capacity: 2);
        station.AddSpace(NewSpace("A-01"));
        station.AddSpace(NewSpace("A-02"));

        var act = () => station.UpdateDetails("New", ValidAddress(), 1, true, null, null);

        act.Should().Throw<StationException>().Which.ParamName.Should().Be("totalCapacity");
    }

    [Fact]
    public void Station_UpdateDetails_RejectsInactiveStation()
    {
        var station = NewStation();
        station.Deactivate();

        var act = () => station.UpdateDetails("New", ValidAddress(), 2, true, null, null);

        act.Should().Throw<StationException>().WithMessage("*estação excluída*");
    }

    [Fact]
    public void Station_ChangeStatus_ChangesStatus()
    {
        var station = NewStation();

        station.ChangeStatus(StationStatus.Maintenance);

        station.Status.Should().Be(StationStatus.Maintenance);
    }

    [Theory]
    [InlineData(StationStatus.None)]
    [InlineData((StationStatus)99)]
    public void Station_ChangeStatus_RejectsInvalidStatus(StationStatus status)
    {
        var act = () => NewStation().ChangeStatus(status);

        act.Should().Throw<StationException>().Which.ParamName.Should().Be("status");
    }

    [Fact]
    public void Station_ChangeStatus_RejectsDeactivationWhileSpaceIsOccupied()
    {
        var station = NewStation();
        var space = NewSpace();
        space.Occupy(NewVehicle());
        station.AddSpace(space);

        var act = () => station.ChangeStatus(StationStatus.Inactive);

        act.Should().Throw<StationException>().WithMessage("*houver vagas ocupadas*");
        station.Status.Should().Be(StationStatus.Active);
    }

    [Fact]
    public void Station_ChangeStatus_RejectsInactiveStation()
    {
        var station = NewStation();
        station.Deactivate();

        var act = () => station.ChangeStatus(StationStatus.Active);

        act.Should().Throw<StationException>().WithMessage("*estação excluída*");
    }

    [Fact]
    public void Station_Deactivate_RejectsActiveSpaces()
    {
        var station = NewStation();
        station.AddSpace(NewSpace());

        var act = () => station.Deactivate();

        act.Should().Throw<StationException>().WithMessage("*vagas ativas vinculadas*");
        station.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Station_Deactivate_AllowsOnlyInactiveSpacesAndIsIdempotent()
    {
        var station = NewStation();
        var space = NewSpace();
        station.AddSpace(space);
        space.Deactivate();

        station.Deactivate();
        station.Deactivate();

        station.IsActive.Should().BeFalse();
        station.Status.Should().Be(StationStatus.Inactive);
    }

    private static Address ValidAddress() => Address.Create("Rua A", "1", "Centro", "Curitiba", "PR", "80000123");

    private static Station NewStation(
        int capacity = 2,
        bool is24Hours = true,
        TimeOnly? openingTime = null,
        TimeOnly? closingTime = null,
        StationStatus status = StationStatus.Active,
        string? referencePoint = null) =>
        new(1, " Estação Central ", ValidAddress(), capacity, is24Hours, openingTime, closingTime, status, referencePoint);

    private static Space NewSpace(string code = "A-01") => new(1, code, SpaceType.Shared, null, false);

    private static Vehicle NewVehicle(
        VehicleType category = VehicleType.Scooter,
        string serialCode = "SCT-001",
        bool isElectric = false,
        int? batteryLevel = null) =>
        new(category, "Urban Model", serialCode, isElectric, batteryLevel);
}
