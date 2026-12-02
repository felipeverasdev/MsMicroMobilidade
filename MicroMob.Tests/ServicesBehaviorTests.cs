using FluentAssertions;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Services;
using NSubstitute;

namespace MicroMob.Tests;

public class ServicesBehaviorTests
{
    [Fact]
    public async Task CreateStationService_RejectsDuplicateNormalizedNameWithoutAdding()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.ExistsByNameAsync("Central").Returns(true);
        var service = new CreateStationService(repository);

        var act = () => service.ExecuteAsync(StationRequest(name: " Central "));

        await act.Should().ThrowAsync<StationException>();
        await repository.DidNotReceive().AddAsync(Arg.Any<Station>());
        await repository.Received(1).ExistsByNameAsync("Central");
    }

    [Fact]
    public async Task CreateStationService_SkipsDuplicateLookupForBlankNameAndPropagatesValidationError()
    {
        var repository = Substitute.For<IStationRepository>();
        var service = new CreateStationService(repository);

        var act = () => service.ExecuteAsync(StationRequest(name: "  "));

        await act.Should().ThrowAsync<StationException>();
        await repository.DidNotReceive().ExistsByNameAsync(Arg.Any<string>());
        await repository.DidNotReceive().AddAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task CreateStationService_AddsValidStationAndReturnsMappedResponse()
    {
        var repository = Substitute.For<IStationRepository>();
        var service = new CreateStationService(repository);

        var response = await service.ExecuteAsync(StationRequest(name: " Central ", referencePoint: " Entrance "));

        response.Name.Should().Be("Central");
        response.ReferencePoint.Should().Be("Entrance");
        response.TotalCapacity.Should().Be(4);
        response.Address.ZipCode.Should().Be("80000123");
        await repository.Received(1).AddAsync(Arg.Is<Station>(station => station.Name == "Central"));
    }

    [Fact]
    public async Task CreateStationService_RejectsNullAddress()
    {
        var repository = Substitute.For<IStationRepository>();
        var service = new CreateStationService(repository);

        var act = () => service.ExecuteAsync(new CreateStationRequest("Central", null!, 4, true, null, null, StationStatus.Active, null));

        (await act.Should().ThrowAsync<StationException>()).Which.ParamName.Should().Be("Address");
        await repository.DidNotReceive().AddAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task UpdateStationService_ReturnsNullWhenStationIsMissingWithoutOtherCalls()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(7).Returns((Station?)null);
        var service = new UpdateStationService(repository);

        var result = await service.ExecuteAsync(7, UpdateStationRequest());

        result.Should().BeNull();
        await repository.DidNotReceive().ExistsByNameExcludingIdAsync(Arg.Any<string>(), Arg.Any<long>());
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task UpdateStationService_RejectsDuplicateNameWithoutUpdating()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(7).Returns(NewStation());
        repository.ExistsByNameExcludingIdAsync("Changed", 7).Returns(true);
        var service = new UpdateStationService(repository);

        var act = () => service.ExecuteAsync(7, UpdateStationRequest(name: " Changed "));

        await act.Should().ThrowAsync<StationException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task UpdateStationService_SkipsNameLookupWhenBlankAndRejectsNullAddress()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(7).Returns(NewStation());
        var service = new UpdateStationService(repository);

        var act = () => service.ExecuteAsync(7, new UpdateStationRequest(" ", null!, 4, true, null, null, null));

        (await act.Should().ThrowAsync<StationException>()).Which.ParamName.Should().Be("Address");
        await repository.DidNotReceive().ExistsByNameExcludingIdAsync(Arg.Any<string>(), Arg.Any<long>());
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task UpdateStationService_UpdatesStationAndReturnsMappedResponse()
    {
        var repository = Substitute.For<IStationRepository>();
        var station = NewStation();
        repository.GetByIdWithSpacesAsync(7).Returns(station);
        var service = new UpdateStationService(repository);

        var response = await service.ExecuteAsync(7, UpdateStationRequest(name: " Updated ", referencePoint: " Gate "));

        response.Should().NotBeNull();
        response!.Name.Should().Be("Updated");
        response.ReferencePoint.Should().Be("Gate");
        await repository.Received(1).ExistsByNameExcludingIdAsync("Updated", 7);
        await repository.Received(1).UpdateAsync(station);
    }

    [Fact]
    public async Task DeleteStationService_ReturnsFalseWhenMissing()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(9).Returns((Station?)null);
        var service = new DeleteStationService(repository);

        var result = await service.ExecuteAsync(9);

        result.Should().BeFalse();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task DeleteStationService_DeactivatesAndPersistsExistingStation()
    {
        var repository = Substitute.For<IStationRepository>();
        var station = NewStation();
        repository.GetByIdWithSpacesAsync(9).Returns(station);
        var service = new DeleteStationService(repository);

        var result = await service.ExecuteAsync(9);

        result.Should().BeTrue();
        station.IsActive.Should().BeFalse();
        await repository.Received(1).UpdateAsync(station);
    }

    [Fact]
    public async Task GetStationService_ReturnsNullWhenMissing()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(9).Returns((Station?)null);
        var service = new GetStationService(repository);

        var result = await service.ExecuteAsync(9);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetStationService_ReturnsMappedStation()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(9).Returns(NewStation());
        var service = new GetStationService(repository);

        var result = await service.ExecuteAsync(9);

        result.Should().NotBeNull();
        result!.Address.State.Should().Be("PR");
        result.AvailableSpacesCount.Should().Be(0);
    }

    [Fact]
    public async Task GetAllStationsService_ReturnsMappedRepositoryResults()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetAllAsync().Returns([NewStation("One"), NewStation("Two")]);
        var service = new GetAllStationsService(repository);

        var result = (await service.ExecuteAsync()).ToArray();

        result.Select(station => station.Name).Should().Equal("One", "Two");
    }

    [Fact]
    public async Task ChangeStationStatusService_ReturnsNullWhenMissing()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(9).Returns((Station?)null);
        var service = new ChangeStationStatusService(repository);

        var result = await service.ExecuteAsync(9, new UpdateStationStatusRequest(StationStatus.Maintenance));

        result.Should().BeNull();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task ChangeStationStatusService_ChangesStatusAndPersistsStation()
    {
        var repository = Substitute.For<IStationRepository>();
        var station = NewStation();
        repository.GetByIdWithSpacesAsync(9).Returns(station);
        var service = new ChangeStationStatusService(repository);

        var result = await service.ExecuteAsync(9, new UpdateStationStatusRequest(StationStatus.Maintenance));

        result.Should().NotBeNull();
        result!.Status.Should().Be(StationStatus.Maintenance);
        await repository.Received(1).UpdateAsync(station);
    }

    [Fact]
    public async Task CreateSpaceService_RejectsDuplicateNormalizedCodeWithoutAdding()
    {
        var spaceRepository = Substitute.For<ISpaceRepository>();
        var stationRepository = Substitute.For<IStationRepository>();
        spaceRepository.ExistsByCodeAsync("A-01").Returns(true);
        var service = new CreateSpaceService(spaceRepository, stationRepository);

        var act = () => service.ExecuteAsync(SpaceRequest(code: " a-01 "));

        await act.Should().ThrowAsync<SpaceException>();
        await stationRepository.DidNotReceive().GetByIdWithSpacesAsync(Arg.Any<long>());
        await spaceRepository.DidNotReceive().AddAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task CreateSpaceService_ThrowsWhenStationDoesNotExist()
    {
        var spaceRepository = Substitute.For<ISpaceRepository>();
        var stationRepository = Substitute.For<IStationRepository>();
        stationRepository.GetByIdWithSpacesAsync(3).Returns((Station?)null);
        var service = new CreateSpaceService(spaceRepository, stationRepository);

        var act = () => service.ExecuteAsync(SpaceRequest());

        (await act.Should().ThrowAsync<SpaceException>()).Which.ParamName.Should().Be("StationId");
        await spaceRepository.DidNotReceive().AddAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task CreateSpaceService_AddsSpaceToStationAndRepository()
    {
        var spaceRepository = Substitute.For<ISpaceRepository>();
        var stationRepository = Substitute.For<IStationRepository>();
        var station = NewStation();
        stationRepository.GetByIdWithSpacesAsync(3).Returns(station);
        var service = new CreateSpaceService(spaceRepository, stationRepository);

        var result = await service.ExecuteAsync(SpaceRequest(code: " a-01 "));

        result.Code.Should().Be("A-01");
        result.StationId.Should().Be(3);
        station.RegisteredSpacesCount.Should().Be(1);
        await spaceRepository.Received(1).ExistsByCodeAsync("A-01");
        await spaceRepository.Received(1).AddAsync(Arg.Is<Space>(space => space.Code == "A-01"));
    }

    [Fact]
    public async Task CreateSpaceService_SkipsDuplicateLookupForBlankCodeAndPropagatesDomainValidation()
    {
        var spaceRepository = Substitute.For<ISpaceRepository>();
        var stationRepository = Substitute.For<IStationRepository>();
        stationRepository.GetByIdWithSpacesAsync(3).Returns(NewStation());
        var service = new CreateSpaceService(spaceRepository, stationRepository);

        var act = () => service.ExecuteAsync(SpaceRequest(code: " "));

        (await act.Should().ThrowAsync<SpaceException>()).Which.ParamName.Should().Be("code");
        await spaceRepository.DidNotReceive().ExistsByCodeAsync(Arg.Any<string>());
        await spaceRepository.DidNotReceive().AddAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task UpdateSpaceService_ReturnsNullWhenMissingWithoutCheckingUniqueness()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var id = Guid.NewGuid();
        repository.GetByIdAsync(id).Returns((Space?)null);
        var service = new UpdateSpaceService(repository);

        var result = await service.ExecuteAsync(id, SpaceUpdateRequest());

        result.Should().BeNull();
        await repository.DidNotReceive().ExistsByCodeExcludingIdAsync(Arg.Any<string>(), Arg.Any<Guid>());
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task UpdateSpaceService_RejectsDuplicateNormalizedCodeWithoutUpdating()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var space = NewSpace();
        repository.GetByIdAsync(space.Id).Returns(space);
        repository.ExistsByCodeExcludingIdAsync("B-02", space.Id).Returns(true);
        var service = new UpdateSpaceService(repository);

        var act = () => service.ExecuteAsync(space.Id, SpaceUpdateRequest(code: " b-02 "));

        await act.Should().ThrowAsync<SpaceException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task UpdateSpaceService_UpdatesSpaceAndReturnsMappedResponse()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var space = NewSpace();
        repository.GetByIdAsync(space.Id).Returns(space);
        var service = new UpdateSpaceService(repository);

        var result = await service.ExecuteAsync(space.Id, SpaceUpdateRequest(code: " b-02 "));

        result.Should().NotBeNull();
        result!.Code.Should().Be("B-02");
        result.AllowedVehicleType.Should().Be(VehicleType.Bicycle);
        await repository.Received(1).ExistsByCodeExcludingIdAsync("B-02", space.Id);
        await repository.Received(1).UpdateAsync(space);
    }

    [Fact]
    public async Task UpdateSpaceService_SkipsUniquenessCheckForBlankCodeAndPropagatesDomainValidation()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var space = NewSpace();
        repository.GetByIdAsync(space.Id).Returns(space);
        var service = new UpdateSpaceService(repository);

        var act = () => service.ExecuteAsync(space.Id, SpaceUpdateRequest(code: " "));

        await act.Should().ThrowAsync<SpaceException>();
        await repository.DidNotReceive().ExistsByCodeExcludingIdAsync(Arg.Any<string>(), Arg.Any<Guid>());
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task DeleteSpaceService_ReturnsFalseWhenMissing()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var id = Guid.NewGuid();
        repository.GetByIdAsync(id).Returns((Space?)null);
        var service = new DeleteSpaceService(repository);

        var result = await service.ExecuteAsync(id);

        result.Should().BeFalse();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task DeleteSpaceService_DeactivatesAndPersistsExistingSpace()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var space = NewSpace();
        repository.GetByIdAsync(space.Id).Returns(space);
        var service = new DeleteSpaceService(repository);

        var result = await service.ExecuteAsync(space.Id);

        result.Should().BeTrue();
        space.IsActive.Should().BeFalse();
        await repository.Received(1).UpdateAsync(space);
    }

    [Fact]
    public async Task GetSpaceService_ReturnsNullWhenMissing()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var id = Guid.NewGuid();
        repository.GetByIdAsync(id).Returns((Space?)null);
        var service = new GetSpaceService(repository);

        var result = await service.ExecuteAsync(id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetSpaceService_ReturnsMappedSpace()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var space = NewSpace();
        repository.GetByIdAsync(space.Id).Returns(space);
        var service = new GetSpaceService(repository);

        var result = await service.ExecuteAsync(space.Id);

        result.Should().NotBeNull();
        result!.Id.Should().Be(space.Id);
        result.Code.Should().Be("A-01");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(3L)]
    public async Task GetAllSpacesService_PassesOptionalStationFilterAndMapsResults(long? stationId)
    {
        var repository = Substitute.For<ISpaceRepository>();
        repository.GetAllAsync(stationId).Returns([NewSpace("A-01"), NewSpace("B-02")]);
        var service = new GetAllSpacesService(repository);

        var results = (await service.ExecuteAsync(stationId)).ToArray();

        results.Select(space => space.Code).Should().Equal("A-01", "B-02");
        await repository.Received(1).GetAllAsync(stationId);
    }

    [Fact]
    public async Task ReleaseSpaceService_ReturnsNullWhenMissing()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var id = Guid.NewGuid();
        repository.GetByIdAsync(id).Returns((Space?)null);
        var service = new ReleaseSpaceService(repository);

        var result = await service.ExecuteAsync(id);

        result.Should().BeNull();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task ReleaseSpaceService_ReleasesAndPersistsExistingSpace()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var space = NewSpace();
        space.Occupy(VehicleType.Scooter);
        repository.GetByIdAsync(space.Id).Returns(space);
        var service = new ReleaseSpaceService(repository);

        var result = await service.ExecuteAsync(space.Id);

        result.Should().NotBeNull();
        result!.IsOccupied.Should().BeFalse();
        result.CurrentVehicleType.Should().BeNull();
        await repository.Received(1).UpdateAsync(space);
    }

    [Fact]
    public async Task OccupySpaceService_PropagatesDomainErrorAndDoesNotPersist()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var space = new Space(3, "A-01", VehicleType.Bicycle, false);
        repository.GetByIdAsync(space.Id).Returns(space);
        var service = new OccupySpaceService(repository);

        var act = () => service.ExecuteAsync(space.Id, new OccupySpaceRequest(VehicleType.Scooter));

        await act.Should().ThrowAsync<SpaceException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    private static AddressRequest AddressRequest() => new("Rua A", "1", "Centro", "Curitiba", "PR", "80000123", null);

    private static CreateStationRequest StationRequest(
        string name = "Central",
        AddressRequest? address = null,
        string? referencePoint = null) =>
        new(name, address ?? AddressRequest(), 4, true, null, null, StationStatus.Active, referencePoint);

    private static UpdateStationRequest UpdateStationRequest(
        string name = "Changed",
        AddressRequest? address = null,
        string? referencePoint = null) =>
        new(name, address ?? AddressRequest(), 4, true, null, null, referencePoint);

    private static CreateSpaceRequest SpaceRequest(string code = "A-01") =>
        new(3, code, VehicleType.Shared, false);

    private static UpdateSpaceRequest SpaceUpdateRequest(string code = "B-02") =>
        new(code, VehicleType.Bicycle, false);

    private static Address ValidAddress() => Address.Create("Rua A", "1", "Centro", "Curitiba", "PR", "80000123");

    private static Station NewStation(string name = "Central") =>
        new(name, ValidAddress(), 4, true, null, null, StationStatus.Active);

    private static Space NewSpace(string code = "A-01") => new(3, code, VehicleType.Shared, false);
}
