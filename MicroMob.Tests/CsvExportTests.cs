using System.Text;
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

public class CsvExportTests
{
    [Fact]
    public void CsvHelper_EscapesSpecialCharsAndPreventsFormulaInjection()
    {
        var line = CsvHelper.BuildLine("Estação; Central", "Valor \"especial\"", "=SUM(A1:A2)", "+123", "-cmd", "@hack", null);

        line.Should().Be("\"Estação; Central\";\"Valor \"\"especial\"\"\";'=SUM(A1:A2);'+123;'-cmd;'@hack;");
    }

    [Fact]
    public void CsvHelper_ToUtf8Bytes_PrependsBomAndPreservesPortugueseAccents()
    {
        var builder = new StringBuilder();
        builder.AppendLine(CsvHelper.BuildLine("Estação", "São Paulo"));

        var bytes = CsvHelper.ToUtf8Bytes(builder);

        bytes.Take(3).Should().Equal(0xEF, 0xBB, 0xBF);
        Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3).Should().Contain("Estação;São Paulo");
    }

    [Fact]
    public async Task UserService_ExportCsvAsync_SupportsCurrentPageAndFullExportWithFilters()
    {
        using var cts = new CancellationTokenSource();
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create("52998224725"), SampleAddress(), UserRole.Operator, "$2a$11$secretHash");
        var pagination = new PaginationRequest(2, 50);
        var repository = Substitute.For<IUserRepository>();
        repository.GetAllAsync(pagination, UserRole.Operator, UserStatus.Active, "maria", cts.Token)
            .Returns(((IReadOnlyCollection<User>)new[] { user }, 120));
        repository.GetAllForExportAsync(UserRole.Operator, UserStatus.Active, "maria", cts.Token)
            .Returns(new[] { user });
        var service = new UserService(repository, Substitute.For<IVehicleRepository>(), Substitute.For<IPasswordHasher>(), NullLogger<UserService>.Instance);

        var pageCsv = DecodeCsv(await service.ExportCsvAsync(pagination, exportAll: false, UserRole.Operator, UserStatus.Active, "maria", UserRole.Admin, cts.Token));
        var fullCsv = DecodeCsv(await service.ExportCsvAsync(pagination, exportAll: true, UserRole.Operator, UserStatus.Active, "maria", UserRole.Admin, cts.Token));

        pageCsv.Should().Contain("Nome;E-mail;CPF;Função;Status;Cidade;UF");
        pageCsv.Should().Contain("Maria Silva;maria@micromob.com;***.982.247-**;Operator;Active;Curitiba;PR");
        pageCsv.Should().NotContain("secretHash");
        pageCsv.Should().NotContain("52998224725");
        fullCsv.Should().Be(pageCsv);
        await repository.Received(1).GetAllAsync(pagination, UserRole.Operator, UserStatus.Active, "maria", cts.Token);
        await repository.Received(1).GetAllForExportAsync(UserRole.Operator, UserStatus.Active, "maria", cts.Token);
    }

    [Fact]
    public async Task UserService_ExportCsvAsync_RejectsInvalidFilters()
    {
        var repository = Substitute.For<IUserRepository>();
        var service = new UserService(repository, Substitute.For<IVehicleRepository>(), Substitute.For<IPasswordHasher>(), NullLogger<UserService>.Instance);

        await FluentActions.Invoking(() => service.ExportCsvAsync(role: (UserRole)99)).Should().ThrowAsync<UserException>();
        await FluentActions.Invoking(() => service.ExportCsvAsync(status: (UserStatus)99)).Should().ThrowAsync<UserException>();
    }

    [Fact]
    public async Task UserService_StatusFilter_IsRestrictedToAdmin()
    {
        var repository = Substitute.For<IUserRepository>();
        var service = new UserService(repository, Substitute.For<IVehicleRepository>(), Substitute.For<IPasswordHasher>(), NullLogger<UserService>.Instance);

        await FluentActions.Invoking(() => service.GetAllAsync(status: UserStatus.Active, requesterRole: UserRole.Operator))
            .Should().ThrowAsync<ForbiddenException>();
        await FluentActions.Invoking(() => service.ExportCsvAsync(status: UserStatus.Inactive, requesterRole: UserRole.Operator))
            .Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task StationService_ExportCsvAsync_SupportsCurrentPageAndFullExportWithFilters()
    {
        using var cts = new CancellationTokenSource();
        var station = new Station(2, "Estação Central", SampleAddress(), 10, true, null, null, StationStatus.Active);
        var operatorUser = new User("Carlos Operador", Email.Create("carlos@micromob.com"), Cpf.Create("52998224725"), SampleAddress(), UserRole.Operator, "hash");
        typeof(Station).GetProperty(nameof(Station.User))!.SetValue(station, operatorUser);
        var pagination = new PaginationRequest(1, 25);

        var repository = Substitute.For<IStationRepository>();
        repository.GetAllAsync(pagination, StationStatus.Active, "Central", true, false, cts.Token)
            .Returns(((IReadOnlyCollection<Station>)new[] { station }, 1));
        repository.GetAllForExportAsync(StationStatus.Active, "Central", true, false, cts.Token)
            .Returns(new[] { station });
        var service = new StationService(repository, Substitute.For<IUserRepository>(), NullLogger<StationService>.Instance);

        var pageCsv = DecodeCsv(await service.ExportCsvAsync(pagination, exportAll: false, StationStatus.Active, "Central", true, false, cts.Token));
        var fullCsv = DecodeCsv(await service.ExportCsvAsync(pagination, exportAll: true, StationStatus.Active, "Central", true, false, cts.Token));

        pageCsv.Should().Contain("Nome;Operador;Status;");
        pageCsv.Should().Contain("Estação Central;Carlos Operador;Active;");
        fullCsv.Should().Be(pageCsv);
        await repository.Received(1).GetAllAsync(pagination, StationStatus.Active, "Central", true, false, cts.Token);
        await repository.Received(1).GetAllForExportAsync(StationStatus.Active, "Central", true, false, cts.Token);
    }

    [Fact]
    public async Task StationService_GetAllAsync_ForwardsSpaceAvailabilityFiltersToRepository()
    {
        using var cts = new CancellationTokenSource();
        var pagination = new PaginationRequest(1, 10);
        var repository = Substitute.For<IStationRepository>();
        repository.GetAllAsync(pagination, StationStatus.Active, null, true, true, cts.Token)
            .Returns(((IReadOnlyCollection<Station>)Array.Empty<Station>(), 0));
        var service = new StationService(repository, Substitute.For<IUserRepository>(), NullLogger<StationService>.Instance);

        var result = await service.GetAllAsync(pagination, StationStatus.Active, null, hasAvailableSpaces: true, hasOccupiedSpaces: true, ct: cts.Token);

        result.Items.Should().BeEmpty();
        await repository.Received(1).GetAllAsync(pagination, StationStatus.Active, null, true, true, cts.Token);
    }

    [Fact]
    public async Task SpaceService_ExportCsvAsync_SupportsCurrentPageAndFullExportWithFilters()
    {
        using var cts = new CancellationTokenSource();
        var station = new Station(2, "Estação Norte", SampleAddress(), 10, true, null, null, StationStatus.Active);
        var space = new Space(5, "A-01", SpaceType.Shared, null, true);
        typeof(Space).GetProperty(nameof(Space.Station))!.SetValue(space, station);
        space.Occupy(new Vehicle(VehicleType.Scooter, "Xiaomi M365", "SCT-001", true, 85));
        var pagination = new PaginationRequest(1, 50);

        var repository = Substitute.For<ISpaceRepository>();
        repository.GetAllAsync(pagination, 5, SpaceType.Shared, true, "A-01", cts.Token)
            .Returns(((IReadOnlyCollection<Space>)new[] { space }, 1));
        repository.GetAllForExportAsync(5, SpaceType.Shared, true, "A-01", cts.Token)
            .Returns(new[] { space });
        var service = new SpaceService(repository, Substitute.For<IStationRepository>(), Substitute.For<IVehicleRepository>(), NullLogger<SpaceService>.Instance);

        var pageCsv = DecodeCsv(await service.ExportCsvAsync(pagination, exportAll: false, 5, SpaceType.Shared, true, "A-01", cts.Token));
        var fullCsv = DecodeCsv(await service.ExportCsvAsync(pagination, exportAll: true, 5, SpaceType.Shared, true, "A-01", cts.Token));

        pageCsv.Should().Contain("Estação;Código;Tipo;Veículo Permitido;Ponto de Recarga;Situação;Veículo Estacionado");
        pageCsv.Should().Contain("Estação Norte;A-01;Shared;Todos;Sim;Ocupada;Xiaomi M365 (SCT-001)");
        fullCsv.Should().Be(pageCsv);
        await repository.Received(1).GetAllAsync(pagination, 5, SpaceType.Shared, true, "A-01", cts.Token);
        await repository.Received(1).GetAllForExportAsync(5, SpaceType.Shared, true, "A-01", cts.Token);
    }

    [Fact]
    public async Task VehicleService_ExportCsvAsync_SupportsCurrentPageAndFullExportWithFilters()
    {
        using var cts = new CancellationTokenSource();
        var vehicle = new Vehicle(VehicleType.Scooter, "Xiaomi M365", "SCT-001", true, 90);
        var pagination = new PaginationRequest(3, 50);
        var repository = Substitute.For<IVehicleRepository>();
        repository.GetAllAsync(pagination, VehicleType.Scooter, VehicleStatus.Available, true, null, "Xiaomi", cts.Token)
            .Returns(((IReadOnlyCollection<Vehicle>)new[] { vehicle }, 150));
        repository.GetAllForExportAsync(VehicleType.Scooter, VehicleStatus.Available, true, "Xiaomi", cts.Token)
            .Returns(new[] { vehicle });
        var service = new VehicleService(repository, NullLogger<VehicleService>.Instance);

        var pageCsv = DecodeCsv(await service.ExportCsvAsync(pagination, exportAll: false, VehicleType.Scooter, VehicleStatus.Available, true, "Xiaomi", cts.Token));
        var fullCsv = DecodeCsv(await service.ExportCsvAsync(pagination, exportAll: true, VehicleType.Scooter, VehicleStatus.Available, true, "Xiaomi", cts.Token));

        pageCsv.Should().Contain("Modelo;Número de Série;Categoria;Elétrico;Bateria (%);Status;Vaga Atual");
        pageCsv.Should().Contain("Xiaomi M365;SCT-001;Scooter;Sim;90;Available;");
        fullCsv.Should().Be(pageCsv);
        await repository.Received(1).GetAllAsync(pagination, VehicleType.Scooter, VehicleStatus.Available, true, null, "Xiaomi", cts.Token);
        await repository.Received(1).GetAllForExportAsync(VehicleType.Scooter, VehicleStatus.Available, true, "Xiaomi", cts.Token);
    }

    private static Address SampleAddress() => Address.Create("Rua A", "10", "Centro", "Curitiba", "PR", "80000123");

    private static string DecodeCsv(byte[] bytes) => Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
}
