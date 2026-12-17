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

public class BusinessRulesTests
{
    private const string ValidCpf1 = "52998224725";
    private const string ValidPasswordHash = "$2a$11$hashedpasswordvalue";

    [Fact]
    public async Task CreateUserService_ForcesCustomerRoleForUnauthenticatedSelfRegistration()
    {
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.Hash(Arg.Any<string>()).Returns(ValidPasswordHash);
        var service = new CreateUserService(repository, hasher, NullLogger<CreateUserService>.Instance);

        var response = await service.ExecuteAsync(
            new CreateUserRequest("João Cliente", "joao@micromob.com", ValidCpf1, SampleAddressRequest(), UserRole.Operator, "Senha123"),
            requesterRole: null);

        response.Role.Should().Be(UserRole.Customer);
        await repository.Received(1).AddAsync(Arg.Is<User>(u => u.Role == UserRole.Customer));
    }

    [Fact]
    public async Task CreateUserService_AllowsAdminToCreateOperatorAndRejectsNonAdminCreators()
    {
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.Hash(Arg.Any<string>()).Returns(ValidPasswordHash);
        var service = new CreateUserService(repository, hasher, NullLogger<CreateUserService>.Instance);

        var request = new CreateUserRequest("Carlos Operador", "carlos@micromob.com", ValidCpf1, SampleAddressRequest(), UserRole.Operator, "Senha123");

        var created = await service.ExecuteAsync(request, requesterRole: UserRole.Admin);
        created.Role.Should().Be(UserRole.Operator);

        await FluentActions.Invoking(() => service.ExecuteAsync(request, requesterRole: UserRole.Operator))
            .Should().ThrowAsync<ForbiddenException>();
        await FluentActions.Invoking(() => service.ExecuteAsync(request, requesterRole: UserRole.Customer))
            .Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task UpdateUserService_RejectsOperatorEditingAnotherUserOrChangingOwnRole()
    {
        var repository = Substitute.For<IUserRepository>();
        var operatorUser = NewUser(UserRole.Operator);
        repository.GetByIdAsync(10).Returns(operatorUser);
        var service = new UpdateUserService(repository, NullLogger<UpdateUserService>.Instance);

        var updateOther = () => service.ExecuteAsync(
            20,
            new UpdateUserRequest("Outro", "outro@micromob.com", SampleAddressRequest(), UserRole.Customer),
            requesterId: 10,
            requesterRole: UserRole.Operator);

        var promoteSelf = () => service.ExecuteAsync(
            10,
            new UpdateUserRequest("Operador", "maria@micromob.com", SampleAddressRequest(), UserRole.Customer),
            requesterId: 10,
            requesterRole: UserRole.Operator);

        await updateOther.Should().ThrowAsync<ForbiddenException>();
        await promoteSelf.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task DeleteUserService_BlocksDeletingCustomerWithVehicleInUse()
    {
        var userRepository = Substitute.For<IUserRepository>();
        var vehicleRepository = Substitute.For<IVehicleRepository>();
        var customer = NewUser(UserRole.Customer);
        userRepository.GetByIdWithStationsAsync(15).Returns(customer);
        vehicleRepository.ExistsByCurrentUserIdAsync(15).Returns(true);
        var service = new DeleteUserService(userRepository, vehicleRepository, NullLogger<DeleteUserService>.Instance);

        var act = () => service.ExecuteAsync(15, 15, UserRole.Customer);

        await act.Should().ThrowAsync<UserException>().WithMessage("*veículo em uso*");
        await userRepository.DidNotReceive().UpdateAsync(Arg.Any<User>());
    }

    [Fact]
    public void User_RootCannotBeDemotedDeactivatedOrLinkedToStation()
    {
        var root = NewUser(UserRole.Admin);
        var station = NewStation(ownerId: 1);

        FluentActions.Invoking(() => root.AddStation(station)).Should().Throw<UserException>();
        FluentActions.Invoking(() => root.ChangeStatus(UserStatus.Inactive)).Should().Throw<UserException>();
        FluentActions.Invoking(() => root.Deactivate()).Should().Throw<UserException>();
        FluentActions.Invoking(() => root.UpdateDetails("Root", root.Email, root.Address, UserRole.Operator)).Should().Throw<UserException>();
    }

    [Fact]
    public async Task CreateStationService_RejectsCustomerAndOperatorCreatingStationForAnotherUser()
    {
        var stationRepository = Substitute.For<IStationRepository>();
        var userRepository = Substitute.For<IUserRepository>();
        var service = new CreateStationService(stationRepository, userRepository, NullLogger<CreateStationService>.Instance);

        await FluentActions.Invoking(() => service.ExecuteAsync(StationRequest(userId: 5), requesterId: 5, requesterRole: UserRole.Customer))
            .Should().ThrowAsync<ForbiddenException>();

        await FluentActions.Invoking(() => service.ExecuteAsync(StationRequest(userId: 9), requesterId: 5, requesterRole: UserRole.Operator))
            .Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task StationServices_EnforceOwnershipForOperatorAndAllowAdmin()
    {
        var stationRepository = Substitute.For<IStationRepository>();
        var stationOwnedBy10 = NewStation(ownerId: 10);
        stationRepository.GetByIdWithSpacesAsync(1).Returns(stationOwnedBy10);

        var updateService = new UpdateStationService(stationRepository, NullLogger<UpdateStationService>.Instance);
        var statusService = new ChangeStationStatusService(stationRepository, NullLogger<ChangeStationStatusService>.Instance);
        var deleteService = new DeleteStationService(stationRepository, NullLogger<DeleteStationService>.Instance);

        var updateRequest = new UpdateStationRequest("Nova Estação", SampleAddressRequest(), 4, true, null, null, null);

        await FluentActions.Invoking(() => updateService.ExecuteAsync(1, updateRequest, requesterId: 20, requesterRole: UserRole.Operator))
            .Should().ThrowAsync<ForbiddenException>();
        await FluentActions.Invoking(() => statusService.ExecuteAsync(1, new UpdateStationStatusRequest(StationStatus.Maintenance), requesterId: 20, requesterRole: UserRole.Operator))
            .Should().ThrowAsync<ForbiddenException>();
        await FluentActions.Invoking(() => deleteService.ExecuteAsync(1, requesterId: 20, requesterRole: UserRole.Operator))
            .Should().ThrowAsync<ForbiddenException>();

        var updatedByOwner = await updateService.ExecuteAsync(1, updateRequest, requesterId: 10, requesterRole: UserRole.Operator);
        updatedByOwner.Name.Should().Be("Nova Estação");

        await deleteService.ExecuteAsync(1, requesterId: 1, requesterRole: UserRole.Admin);
        stationOwnedBy10.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task SpaceManagementServices_EnforceStationOwnershipForOperator()
    {
        var spaceRepository = Substitute.For<ISpaceRepository>();
        var stationRepository = Substitute.For<IStationRepository>();
        var stationOwnedBy10 = NewStation(ownerId: 10);
        var space = NewSpaceInStation(stationOwnedBy10, "A-01");

        stationRepository.GetByIdWithSpacesAsync(1).Returns(stationOwnedBy10);
        spaceRepository.GetByIdAsync(5).Returns(space);

        var createService = new CreateSpaceService(spaceRepository, stationRepository, NullLogger<CreateSpaceService>.Instance);
        var updateService = new UpdateSpaceService(spaceRepository, NullLogger<UpdateSpaceService>.Instance);
        var deleteService = new DeleteSpaceService(spaceRepository, NullLogger<DeleteSpaceService>.Instance);

        await FluentActions.Invoking(() => createService.ExecuteAsync(
                new CreateSpaceRequest(1, "B-01", SpaceType.Shared, null, false),
                requesterId: 20,
                requesterRole: UserRole.Operator))
            .Should().ThrowAsync<ForbiddenException>();

        await FluentActions.Invoking(() => updateService.ExecuteAsync(
                5,
                new UpdateSpaceRequest("A-02", SpaceType.Shared, null, false),
                requesterId: 20,
                requesterRole: UserRole.Operator))
            .Should().ThrowAsync<ForbiddenException>();

        await FluentActions.Invoking(() => deleteService.ExecuteAsync(5, requesterId: 20, requesterRole: UserRole.Operator))
            .Should().ThrowAsync<ForbiddenException>();

        await deleteService.ExecuteAsync(5, requesterId: 10, requesterRole: UserRole.Operator);
        space.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task CustomerPickupAndReturnFlow_AllowsOnlyOneVehicleAtATimeAndAllowsReturnToAnyCompatibleStationSpace()
    {
        const long customerId = 42;
        var stationA = NewStation(ownerId: 10, name: "Estação A");
        var stationB = NewStation(ownerId: 11, name: "Estação B");
        var originSpace = NewSpaceInStation(stationA, "A-01", hasChargingPoint: true);
        var sameStationFreeSpace = NewSpaceInStation(stationA, "A-02", hasChargingPoint: true);
        var otherStationFreeSpace = NewSpaceInStation(stationB, "B-01", hasChargingPoint: true);
        var secondOccupiedSpace = NewSpaceInStation(stationB, "B-02", hasChargingPoint: true);

        var vehicle1 = new Vehicle(VehicleType.Scooter, "Xiaomi M365", "SCT-001", true, 90);
        var vehicle2 = new Vehicle(VehicleType.Bicycle, "Caloi", "BIC-002", false);
        originSpace.Occupy(vehicle1);
        secondOccupiedSpace.Occupy(vehicle2);

        var spaceRepository = Substitute.For<ISpaceRepository>();
        var vehicleRepository = Substitute.For<IVehicleRepository>();

        spaceRepository.GetByIdAsync(1).Returns(originSpace);
        spaceRepository.GetByIdAsync(2).Returns(sameStationFreeSpace);
        spaceRepository.GetByIdAsync(3).Returns(otherStationFreeSpace);
        spaceRepository.GetByIdAsync(4).Returns(secondOccupiedSpace);
        vehicleRepository.GetByIdAsync(101).Returns(vehicle1);
        vehicleRepository.GetByIdAsync(102).Returns(vehicle2);
        vehicleRepository.ExistsByCurrentUserIdAsync(customerId).Returns(false, true, false);

        var releaseService = new ReleaseSpaceService(spaceRepository, vehicleRepository, NullLogger<ReleaseSpaceService>.Instance);
        var occupyService = new OccupySpaceService(spaceRepository, vehicleRepository, NullLogger<OccupySpaceService>.Instance);

        var released = await releaseService.ExecuteAsync(1, customerId, UserRole.Customer);
        released.IsOccupied.Should().BeFalse();
        vehicle1.Status.Should().Be(VehicleStatus.InUse);
        vehicle1.CurrentUserId.Should().Be(customerId);

        await FluentActions.Invoking(() => releaseService.ExecuteAsync(4, customerId, UserRole.Customer))
            .Should().ThrowAsync<SpaceException>().WithMessage("*já possui um veículo em uso*");

        await FluentActions.Invoking(() => occupyService.ExecuteAsync(3, new OccupySpaceRequest(102), customerId, UserRole.Customer))
            .Should().ThrowAsync<ForbiddenException>();

        var returnedToOtherStation = await occupyService.ExecuteAsync(3, new OccupySpaceRequest(101), customerId, UserRole.Customer);
        returnedToOtherStation.IsOccupied.Should().BeTrue();
        vehicle1.Status.Should().Be(VehicleStatus.Available);
        vehicle1.CurrentUserId.Should().BeNull();
        vehicle1.CurrentSpace.Should().BeSameAs(otherStationFreeSpace);

        await releaseService.ExecuteAsync(3, customerId, UserRole.Customer);
        var returnedToSameStationOtherSpace = await occupyService.ExecuteAsync(2, new OccupySpaceRequest(101), customerId, UserRole.Customer);
        returnedToSameStationOtherSpace.IsOccupied.Should().BeTrue();
        vehicle1.CurrentSpace.Should().BeSameAs(sameStationFreeSpace);
    }

    [Fact]
    public async Task OccupyAndRelease_RejectsOperatorOnOtherOperatorsStationAndBlocksParkingInUseVehicle()
    {
        var stationOwnedBy10 = NewStation(ownerId: 10);
        var occupiedSpace = NewSpaceInStation(stationOwnedBy10, "A-01");
        var freeSpace = NewSpaceInStation(stationOwnedBy10, "A-02");
        var parkedVehicle = new Vehicle(VehicleType.Bicycle, "Caloi", "BIC-010", false);
        var rentedVehicle = new Vehicle(VehicleType.Bicycle, "Sense", "BIC-020", false);

        occupiedSpace.Occupy(parkedVehicle);
        var tempSpace = NewSpaceInStation(stationOwnedBy10, "A-99");
        tempSpace.Occupy(rentedVehicle);
        tempSpace.ReleaseForCustomer(99);

        var spaceRepository = Substitute.For<ISpaceRepository>();
        var vehicleRepository = Substitute.For<IVehicleRepository>();
        spaceRepository.GetByIdAsync(1).Returns(occupiedSpace);
        spaceRepository.GetByIdAsync(2).Returns(freeSpace);
        vehicleRepository.GetByIdAsync(20).Returns(rentedVehicle);

        var releaseService = new ReleaseSpaceService(spaceRepository, vehicleRepository, NullLogger<ReleaseSpaceService>.Instance);
        var occupyService = new OccupySpaceService(spaceRepository, vehicleRepository, NullLogger<OccupySpaceService>.Instance);

        await FluentActions.Invoking(() => releaseService.ExecuteAsync(1, requesterId: 20, requesterRole: UserRole.Operator))
            .Should().ThrowAsync<ForbiddenException>();

        await FluentActions.Invoking(() => occupyService.ExecuteAsync(2, new OccupySpaceRequest(20), requesterId: 20, requesterRole: UserRole.Operator))
            .Should().ThrowAsync<ForbiddenException>();

        await FluentActions.Invoking(() => occupyService.ExecuteAsync(2, new OccupySpaceRequest(20), requesterId: 10, requesterRole: UserRole.Operator))
            .Should().ThrowAsync<SpaceException>().WithMessage("*em uso por um cliente*");
    }

    private static Address SampleAddress() =>
        Address.Create("Rua A", "1", "Centro", "Curitiba", "PR", "80000123");

    private static AddressRequest SampleAddressRequest() =>
        new("Rua A", "1", "Centro", "Curitiba", "PR", "80000123", null);

    private static User NewUser(UserRole role) =>
        new("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), role, ValidPasswordHash);

    private static Station NewStation(long ownerId, string name = "Central") =>
        new(ownerId, name, SampleAddress(), 10, true, null, null, StationStatus.Active);

    private static Space NewSpaceInStation(Station station, string code, bool hasChargingPoint = false)
    {
        var space = new Space(station.Id == 0 ? 1 : station.Id, code, SpaceType.Shared, null, hasChargingPoint);
        typeof(Space).GetProperty(nameof(Space.Station))!.SetValue(space, station);
        station.AddSpace(space);
        return space;
    }

    private static CreateStationRequest StationRequest(long userId) =>
        new(userId, "Estação Central", SampleAddressRequest(), 4, true, null, null, StationStatus.Active, null);
}
