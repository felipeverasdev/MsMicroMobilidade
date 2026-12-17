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

public class ServicesBehaviorTests
{
    [Fact]
    public async Task CreateStationService_RejectsDuplicateNormalizedNameWithoutAdding()
    {
        var repository = Substitute.For<IStationRepository>();
        var userRepository = Substitute.For<IUserRepository>();
        repository.ExistsByNameAsync("Central").Returns(true);
        var service = new CreateStationService(repository, userRepository, NullLogger<CreateStationService>.Instance);

        var act = () => service.ExecuteAsync(StationRequest(name: " Central "));

        await act.Should().ThrowAsync<ConflictException>();
        await repository.DidNotReceive().AddAsync(Arg.Any<Station>());
        await repository.Received(1).ExistsByNameAsync("Central");
    }

    [Fact]
    public async Task CreateStationService_SkipsDuplicateLookupForBlankNameAndPropagatesValidationError()
    {
        var repository = Substitute.For<IStationRepository>();
        var userRepository = Substitute.For<IUserRepository>();
        userRepository.GetByIdWithStationsAsync(1).Returns(NewUser());
        var service = new CreateStationService(repository, userRepository, NullLogger<CreateStationService>.Instance);

        var act = () => service.ExecuteAsync(StationRequest(name: "  "));

        await act.Should().ThrowAsync<StationException>();
        await repository.DidNotReceive().ExistsByNameAsync(Arg.Any<string>());
        await repository.DidNotReceive().AddAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task CreateStationService_AddsValidStationForOperatorAndReturnsMappedResponse()
    {
        var repository = Substitute.For<IStationRepository>();
        var userRepository = Substitute.For<IUserRepository>();
        var operatorUser = NewUser(UserRole.Operator);
        userRepository.GetByIdWithStationsAsync(1).Returns(operatorUser);
        var service = new CreateStationService(repository, userRepository, NullLogger<CreateStationService>.Instance);

        var response = await service.ExecuteAsync(StationRequest(name: " Central ", referencePoint: " Entrance "));

        response.UserId.Should().Be(1);
        response.Name.Should().Be("Central");
        response.ReferencePoint.Should().Be("Entrance");
        response.TotalCapacity.Should().Be(4);
        response.Address.ZipCode.Should().Be("80000123");
        operatorUser.Role.Should().Be(UserRole.Operator);
        operatorUser.Stations.Should().HaveCount(1);
        await repository.Received(1).AddAsync(Arg.Is<Station>(station => station.Name == "Central" && station.UserId == 1));
        await userRepository.DidNotReceive().UpdateAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task CreateStationService_RejectsAdminAndCustomerAsStationOwner()
    {
        var repository = Substitute.For<IStationRepository>();
        var userRepository = Substitute.For<IUserRepository>();
        userRepository.GetByIdWithStationsAsync(1).Returns(NewUser(UserRole.Admin));
        userRepository.GetByIdWithStationsAsync(2).Returns(NewUser(UserRole.Customer));
        var service = new CreateStationService(repository, userRepository, NullLogger<CreateStationService>.Instance);

        await FluentActions.Invoking(() => service.ExecuteAsync(StationRequest(userId: 1)))
            .Should().ThrowAsync<StationException>().WithMessage("*administrador principal*");
        await FluentActions.Invoking(() => service.ExecuteAsync(StationRequest(userId: 2)))
            .Should().ThrowAsync<StationException>().WithMessage("*operador ativo*");
        await repository.DidNotReceive().AddAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task CreateStationService_RejectsMissingUserAndInactiveUser()
    {
        var repository = Substitute.For<IStationRepository>();
        var userRepository = Substitute.For<IUserRepository>();
        userRepository.GetByIdWithStationsAsync(99).Returns((User?)null);
        var inactiveUser = NewUser(UserRole.Operator);
        inactiveUser.ChangeStatus(UserStatus.Inactive);
        userRepository.GetByIdWithStationsAsync(2).Returns(inactiveUser);
        var service = new CreateStationService(repository, userRepository, NullLogger<CreateStationService>.Instance);

        await FluentActions.Invoking(() => service.ExecuteAsync(StationRequest(userId: 99)))
            .Should().ThrowAsync<NotFoundException>();
        await FluentActions.Invoking(() => service.ExecuteAsync(StationRequest(userId: 2)))
            .Should().ThrowAsync<UserException>();
        await repository.DidNotReceive().AddAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task CreateStationService_RejectsNullAddress()
    {
        var repository = Substitute.For<IStationRepository>();
        var userRepository = Substitute.For<IUserRepository>();
        userRepository.GetByIdWithStationsAsync(1).Returns(NewUser(UserRole.Operator));
        var service = new CreateStationService(repository, userRepository, NullLogger<CreateStationService>.Instance);

        var act = () => service.ExecuteAsync(new CreateStationRequest(1, "Central", null!, 4, true, null, null, StationStatus.Active, null));

        (await act.Should().ThrowAsync<StationException>()).Which.ParamName.Should().Be("Address");
        await repository.DidNotReceive().AddAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task UpdateStationService_ThrowsWhenStationIsMissingWithoutOtherCalls()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(7).Returns((Station?)null);
        var service = new UpdateStationService(repository, NullLogger<UpdateStationService>.Instance);

        var act = () => service.ExecuteAsync(7, UpdateStationRequest());

        await act.Should().ThrowAsync<NotFoundException>();
        await repository.DidNotReceive().ExistsByNameExcludingIdAsync(Arg.Any<string>(), Arg.Any<long>());
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task UpdateStationService_RejectsDuplicateNameWithoutUpdating()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(7).Returns(NewStation());
        repository.ExistsByNameExcludingIdAsync("Changed", 7).Returns(true);
        var service = new UpdateStationService(repository, NullLogger<UpdateStationService>.Instance);

        var act = () => service.ExecuteAsync(7, UpdateStationRequest(name: " Changed "));

        await act.Should().ThrowAsync<ConflictException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task UpdateStationService_SkipsNameLookupWhenBlankAndRejectsNullAddress()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(7).Returns(NewStation());
        var service = new UpdateStationService(repository, NullLogger<UpdateStationService>.Instance);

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
        var service = new UpdateStationService(repository, NullLogger<UpdateStationService>.Instance);

        var response = await service.ExecuteAsync(7, UpdateStationRequest(name: " Updated ", referencePoint: " Gate "));

        response.Should().NotBeNull();
        response!.Name.Should().Be("Updated");
        response.ReferencePoint.Should().Be("Gate");
        await repository.Received(1).ExistsByNameExcludingIdAsync("Updated", 7);
        await repository.Received(1).UpdateAsync(station);
    }

    [Fact]
    public async Task DeleteStationService_ThrowsWhenMissing()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(9).Returns((Station?)null);
        var service = new DeleteStationService(repository, NullLogger<DeleteStationService>.Instance);

        var act = () => service.ExecuteAsync(9);

        await act.Should().ThrowAsync<NotFoundException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task DeleteStationService_DeactivatesAndPersistsExistingStation()
    {
        var repository = Substitute.For<IStationRepository>();
        var station = NewStation();
        repository.GetByIdWithSpacesAsync(9).Returns(station);
        var service = new DeleteStationService(repository, NullLogger<DeleteStationService>.Instance);

        await service.ExecuteAsync(9);

        station.IsActive.Should().BeFalse();
        await repository.Received(1).UpdateAsync(station);
    }

    [Fact]
    public async Task GetStationService_ThrowsWhenMissing()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(9).Returns((Station?)null);
        var service = new GetStationService(repository, NullLogger<GetStationService>.Instance);

        var act = () => service.ExecuteAsync(9);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetStationService_ReturnsMappedStation()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(9).Returns(NewStation());
        var service = new GetStationService(repository, NullLogger<GetStationService>.Instance);

        var result = await service.ExecuteAsync(9);

        result.Should().NotBeNull();
        result!.Address.State.Should().Be("PR");
        result.AvailableSpacesCount.Should().Be(0);
    }

    [Fact]
    public async Task GetAllStationsService_ReturnsPagedMappedRepositoryResults()
    {
        var repository = Substitute.For<IStationRepository>();
        var pagination = new PaginationRequest(1, 2);
        var stations = new[] { NewStation("One"), NewStation("Two") };
        repository.GetAllAsync(pagination).Returns(((IReadOnlyCollection<Station>)stations, 5));
        var service = new GetAllStationsService(repository, NullLogger<GetAllStationsService>.Instance);

        var result = await service.ExecuteAsync(pagination);

        result.Items.Select(station => station.Name).Should().Equal("One", "Two");
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(2);
        result.TotalCount.Should().Be(5);
        result.TotalPages.Should().Be(3);
        result.HasPrevious.Should().BeFalse();
        result.HasNext.Should().BeTrue();
        await repository.Received(1).GetAllAsync(pagination);
    }

    [Fact]
    public async Task GetAllStationsService_UsesDefaultPaginationWhenNull()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetAllAsync(Arg.Any<PaginationRequest>())
            .Returns(((IReadOnlyCollection<Station>)Array.Empty<Station>(), 0));
        var service = new GetAllStationsService(repository, NullLogger<GetAllStationsService>.Instance);

        var result = await service.ExecuteAsync();

        result.Items.Should().BeEmpty();
        result.Page.Should().Be(PaginationRequest.DefaultPage);
        result.PageSize.Should().Be(PaginationRequest.DefaultPageSize);
        result.TotalCount.Should().Be(0);
        result.TotalPages.Should().Be(0);
    }

    [Fact]
    public async Task ChangeStationStatusService_ThrowsWhenMissing()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(9).Returns((Station?)null);
        var service = new ChangeStationStatusService(repository, NullLogger<ChangeStationStatusService>.Instance);

        var act = () => service.ExecuteAsync(9, new UpdateStationStatusRequest(StationStatus.Maintenance));

        await act.Should().ThrowAsync<NotFoundException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task ChangeStationStatusService_ChangesStatusAndPersistsStation()
    {
        var repository = Substitute.For<IStationRepository>();
        var station = NewStation();
        repository.GetByIdWithSpacesAsync(9).Returns(station);
        var service = new ChangeStationStatusService(repository, NullLogger<ChangeStationStatusService>.Instance);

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
        var service = new CreateSpaceService(spaceRepository, stationRepository, NullLogger<CreateSpaceService>.Instance);

        var act = () => service.ExecuteAsync(SpaceRequest(code: " a-01 "));

        await act.Should().ThrowAsync<ConflictException>();
        await stationRepository.DidNotReceive().GetByIdWithSpacesAsync(Arg.Any<long>());
        await spaceRepository.DidNotReceive().AddAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task CreateSpaceService_ThrowsWhenStationDoesNotExist()
    {
        var spaceRepository = Substitute.For<ISpaceRepository>();
        var stationRepository = Substitute.For<IStationRepository>();
        stationRepository.GetByIdWithSpacesAsync(3).Returns((Station?)null);
        var service = new CreateSpaceService(spaceRepository, stationRepository, NullLogger<CreateSpaceService>.Instance);

        var act = () => service.ExecuteAsync(SpaceRequest());

        (await act.Should().ThrowAsync<NotFoundException>()).Which.ParamName.Should().Be("StationId");
        await spaceRepository.DidNotReceive().AddAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task CreateSpaceService_AddsSpaceToStationAndRepository()
    {
        var spaceRepository = Substitute.For<ISpaceRepository>();
        var stationRepository = Substitute.For<IStationRepository>();
        var station = NewStation();
        stationRepository.GetByIdWithSpacesAsync(3).Returns(station);
        var service = new CreateSpaceService(spaceRepository, stationRepository, NullLogger<CreateSpaceService>.Instance);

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
        var service = new CreateSpaceService(spaceRepository, stationRepository, NullLogger<CreateSpaceService>.Instance);

        var act = () => service.ExecuteAsync(SpaceRequest(code: " "));

        (await act.Should().ThrowAsync<SpaceException>()).Which.ParamName.Should().Be("code");
        await spaceRepository.DidNotReceive().ExistsByCodeAsync(Arg.Any<string>());
        await spaceRepository.DidNotReceive().AddAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task UpdateSpaceService_ThrowsWhenMissingWithoutCheckingUniqueness()
    {
        var repository = Substitute.For<ISpaceRepository>();
        const long id = 10;
        repository.GetByIdAsync(id).Returns((Space?)null);
        var service = new UpdateSpaceService(repository, NullLogger<UpdateSpaceService>.Instance);

        var act = () => service.ExecuteAsync(id, SpaceUpdateRequest());

        await act.Should().ThrowAsync<NotFoundException>();
        await repository.DidNotReceive().ExistsByCodeExcludingIdAsync(Arg.Any<string>(), Arg.Any<long>());
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task UpdateSpaceService_RejectsDuplicateNormalizedCodeWithoutUpdating()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var space = NewSpace();
        repository.GetByIdAsync(space.Id).Returns(space);
        repository.ExistsByCodeExcludingIdAsync("B-02", space.Id).Returns(true);
        var service = new UpdateSpaceService(repository, NullLogger<UpdateSpaceService>.Instance);

        var act = () => service.ExecuteAsync(space.Id, SpaceUpdateRequest(code: " b-02 "));

        await act.Should().ThrowAsync<ConflictException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task UpdateSpaceService_UpdatesSpaceAndReturnsMappedResponse()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var space = NewSpace();
        repository.GetByIdAsync(space.Id).Returns(space);
        var service = new UpdateSpaceService(repository, NullLogger<UpdateSpaceService>.Instance);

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
        var service = new UpdateSpaceService(repository, NullLogger<UpdateSpaceService>.Instance);

        var act = () => service.ExecuteAsync(space.Id, SpaceUpdateRequest(code: " "));

        await act.Should().ThrowAsync<SpaceException>();
        await repository.DidNotReceive().ExistsByCodeExcludingIdAsync(Arg.Any<string>(), Arg.Any<long>());
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task DeleteSpaceService_ThrowsWhenMissing()
    {
        var repository = Substitute.For<ISpaceRepository>();
        const long id = 11;
        repository.GetByIdAsync(id).Returns((Space?)null);
        var service = new DeleteSpaceService(repository, NullLogger<DeleteSpaceService>.Instance);

        var act = () => service.ExecuteAsync(id);

        await act.Should().ThrowAsync<NotFoundException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task DeleteSpaceService_DeactivatesAndPersistsExistingSpace()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var space = NewSpace();
        repository.GetByIdAsync(space.Id).Returns(space);
        var service = new DeleteSpaceService(repository, NullLogger<DeleteSpaceService>.Instance);

        await service.ExecuteAsync(space.Id);

        space.IsActive.Should().BeFalse();
        await repository.Received(1).UpdateAsync(space);
    }

    [Fact]
    public async Task GetSpaceService_ThrowsWhenMissing()
    {
        var repository = Substitute.For<ISpaceRepository>();
        const long id = 12;
        repository.GetByIdAsync(id).Returns((Space?)null);
        var service = new GetSpaceService(repository, NullLogger<GetSpaceService>.Instance);

        var act = () => service.ExecuteAsync(id);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetSpaceService_ReturnsMappedSpace()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var space = NewSpace();
        repository.GetByIdAsync(space.Id).Returns(space);
        var service = new GetSpaceService(repository, NullLogger<GetSpaceService>.Instance);

        var result = await service.ExecuteAsync(space.Id);

        result.Should().NotBeNull();
        result!.Id.Should().Be(space.Id);
        result.Code.Should().Be("A-01");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(3L)]
    public async Task GetAllSpacesService_PassesPaginationAndOptionalStationFilterAndMapsResults(long? stationId)
    {
        var repository = Substitute.For<ISpaceRepository>();
        var pagination = new PaginationRequest(2, 2);
        var spaces = new[] { NewSpace("A-01"), NewSpace("B-02") };
        repository.GetAllAsync(pagination, stationId).Returns(((IReadOnlyCollection<Space>)spaces, 4));
        var service = new GetAllSpacesService(repository, NullLogger<GetAllSpacesService>.Instance);

        var result = await service.ExecuteAsync(pagination, stationId);

        result.Items.Select(space => space.Code).Should().Equal("A-01", "B-02");
        result.Page.Should().Be(2);
        result.PageSize.Should().Be(2);
        result.TotalCount.Should().Be(4);
        result.TotalPages.Should().Be(2);
        result.HasPrevious.Should().BeTrue();
        result.HasNext.Should().BeFalse();
        await repository.Received(1).GetAllAsync(pagination, stationId);
    }

    [Fact]
    public async Task ReleaseSpaceService_ThrowsWhenMissing()
    {
        var repository = Substitute.For<ISpaceRepository>();
        const long id = 13;
        repository.GetByIdAsync(id).Returns((Space?)null);
        var vehicleRepository = Substitute.For<IVehicleRepository>();
        var service = new ReleaseSpaceService(repository, vehicleRepository, NullLogger<ReleaseSpaceService>.Instance);

        var act = () => service.ExecuteAsync(id);

        await act.Should().ThrowAsync<NotFoundException>();
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task ReleaseSpaceService_ReleasesAndPersistsExistingSpace()
    {
        var repository = Substitute.For<ISpaceRepository>();
        var space = NewSpace();
        space.Occupy(new Vehicle(VehicleType.Scooter, "Urban", "SCT-001", false));
        repository.GetByIdAsync(space.Id).Returns(space);
        var vehicleRepository = Substitute.For<IVehicleRepository>();
        var service = new ReleaseSpaceService(repository, vehicleRepository, NullLogger<ReleaseSpaceService>.Instance);

        var result = await service.ExecuteAsync(space.Id);

        result.Should().NotBeNull();
        result!.IsOccupied.Should().BeFalse();
        result.ParkedVehicleId.Should().BeNull();
        result.ParkedVehicle.Should().BeNull();
        await repository.Received(1).UpdateAsync(space);
    }

    [Fact]
    public async Task OccupySpaceService_PropagatesDomainErrorAndDoesNotPersist()
    {
        var spaceRepository = Substitute.For<ISpaceRepository>();
        var vehicleRepository = Substitute.For<IVehicleRepository>();
        var space = new Space(3, "A-01", SpaceType.Normal, VehicleType.Bicycle, false);
        var scooter = new Vehicle(VehicleType.Scooter, "Urban", "SCT-001", false);
        spaceRepository.GetByIdAsync(space.Id).Returns(space);
        vehicleRepository.GetByIdAsync(10).Returns(scooter);
        var service = new OccupySpaceService(spaceRepository, vehicleRepository, NullLogger<OccupySpaceService>.Instance);

        var act = () => service.ExecuteAsync(space.Id, new OccupySpaceRequest(10));

        await act.Should().ThrowAsync<SpaceException>();
        await spaceRepository.DidNotReceive().UpdateAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task CreateStationService_PropagatesInvalidAddressArgumentException()
    {
        var repository = Substitute.For<IStationRepository>();
        var userRepository = Substitute.For<IUserRepository>();
        userRepository.GetByIdWithStationsAsync(1).Returns(NewUser(UserRole.Operator));
        var service = new CreateStationService(repository, userRepository, NullLogger<CreateStationService>.Instance);
        var invalidAddress = new AddressRequest("Rua A", "1", "Centro", "Curitiba", "XX", "80000123", null);

        var act = () => service.ExecuteAsync(StationRequest(address: invalidAddress));

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("state");
        await repository.DidNotReceive().AddAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task UpdateStationService_PropagatesInvalidAddressArgumentException()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(7).Returns(NewStation());
        var service = new UpdateStationService(repository, NullLogger<UpdateStationService>.Instance);
        var invalidAddress = new AddressRequest("Rua A", "1", "Centro", "Curitiba", "PR", "123", null);

        var act = () => service.ExecuteAsync(7, UpdateStationRequest(address: invalidAddress));

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("zipCode");
        await repository.DidNotReceive().UpdateAsync(Arg.Any<Station>());
    }

    [Fact]
    public async Task CreateSpaceService_PropagatesStationExceptionWhenStationCannotAcceptSpace()
    {
        var spaceRepository = Substitute.For<ISpaceRepository>();
        var stationRepository = Substitute.For<IStationRepository>();
        var maintenanceStation = new Station(1, "Central", ValidAddress(), 4, true, null, null, StationStatus.Maintenance);
        stationRepository.GetByIdWithSpacesAsync(3).Returns(maintenanceStation);
        var service = new CreateSpaceService(spaceRepository, stationRepository, NullLogger<CreateSpaceService>.Instance);

        var act = () => service.ExecuteAsync(SpaceRequest());

        await act.Should().ThrowAsync<StationException>().WithMessage("*inativa ou em manutenção*");
        await spaceRepository.DidNotReceive().AddAsync(Arg.Any<Space>());
    }

    [Fact]
    public async Task GetStationService_PropagatesUnexpectedRepositoryExceptionWithoutWrapping()
    {
        var repository = Substitute.For<IStationRepository>();
        repository.GetByIdWithSpacesAsync(9)
            .Returns<Task<Station?>>(_ => throw new InvalidOperationException("Database unavailable"));
        var service = new GetStationService(repository, NullLogger<GetStationService>.Instance);

        var act = () => service.ExecuteAsync(9);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Database unavailable");
    }

    private static AddressRequest AddressRequest() => new("Rua A", "1", "Centro", "Curitiba", "PR", "80000123", null);

    private static CreateStationRequest StationRequest(
        string name = "Central",
        AddressRequest? address = null,
        string? referencePoint = null,
        long userId = 1) =>
        new(userId, name, address ?? AddressRequest(), 4, true, null, null, StationStatus.Active, referencePoint);

    private static UpdateStationRequest UpdateStationRequest(
        string name = "Changed",
        AddressRequest? address = null,
        string? referencePoint = null) =>
        new(name, address ?? AddressRequest(), 4, true, null, null, referencePoint);

    private static CreateSpaceRequest SpaceRequest(string code = "A-01") =>
        new(3, code, SpaceType.Shared, null, false);

    private static UpdateSpaceRequest SpaceUpdateRequest(string code = "B-02") =>
        new(code, SpaceType.Normal, VehicleType.Bicycle, false);

    private static Address ValidAddress() => Address.Create("Rua A", "1", "Centro", "Curitiba", "PR", "80000123");

    private static Station NewStation(string name = "Central") =>
        new(1, name, ValidAddress(), 4, true, null, null, StationStatus.Active);

    private static User NewUser(UserRole role = UserRole.Customer) =>
        new("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create("52998224725"), ValidAddress(), role, "hashed-password");

    private static Space NewSpace(string code = "A-01") => new(3, code, SpaceType.Shared, null, false);
}
