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
    public async Task UserService_ExportCsvAsync_ExportsMaskedCpfWithoutPasswordAndForwardsFilters()
    {
        using var cts = new CancellationTokenSource();
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create("52998224725"), SampleAddress(), UserRole.Operator, "$2a$11$secretHash");
        var repository = Substitute.For<IUserRepository>();
        repository.GetAllForExportAsync(UserRole.Operator, UserStatus.Active, cts.Token).Returns(new[] { user });
        var service = new UserService(repository, Substitute.For<IVehicleRepository>(), Substitute.For<IPasswordHasher>(), NullLogger<UserService>.Instance);

        var bytes = await service.ExportCsvAsync(UserRole.Operator, UserStatus.Active, cts.Token);
        var text = DecodeCsv(bytes);

        text.Should().Contain("Nome;E-mail;CPF;Função;Status;Cidade;UF");
        text.Should().Contain("Maria Silva;maria@micromob.com;***.982.247-**;Operator;Active;Curitiba;PR");
        text.Should().NotContain("secretHash");
        text.Should().NotContain("52998224725");
        await repository.Received(1).GetAllForExportAsync(UserRole.Operator, UserStatus.Active, cts.Token);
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
    public async Task StationService_ExportCsvAsync_RespectsIncludeOperatorFlag()
    {
        using var cts = new CancellationTokenSource();
        var station = new Station(2, "Estação Central", SampleAddress(), 10, true, null, null, StationStatus.Active);
        var operatorUser = new User("Carlos Operador", Email.Create("carlos@micromob.com"), Cpf.Create("52998224725"), SampleAddress(), UserRole.Operator, "hash");
        typeof(Station).GetProperty(nameof(Station.User))!.SetValue(station, operatorUser);

        var repository = Substitute.For<IStationRepository>();
        repository.GetAllForExportAsync(cts.Token).Returns(new[] { station });
        var service = new StationService(repository, Substitute.For<IUserRepository>(), NullLogger<StationService>.Instance);

        var staffCsv = DecodeCsv(await service.ExportCsvAsync(includeOperator: true, cts.Token));
        var customerCsv = DecodeCsv(await service.ExportCsvAsync(includeOperator: false, cts.Token));

        staffCsv.Should().Contain("Nome;Operador;Status;");
        staffCsv.Should().Contain("Estação Central;Carlos Operador;Active;");
        customerCsv.Should().NotContain("Operador");
        customerCsv.Should().NotContain("Carlos Operador");
        customerCsv.Should().Contain("Estação Central;Active;");
    }

    [Fact]
    public async Task SpaceService_ExportCsvAsync_ExportsStationAndParkedVehicleInfo()
    {
        using var cts = new CancellationTokenSource();
        var station = new Station(2, "Estação Norte", SampleAddress(), 10, true, null, null, StationStatus.Active);
        var space = new Space(5, "A-01", SpaceType.Shared, null, true);
        typeof(Space).GetProperty(nameof(Space.Station))!.SetValue(space, station);
        space.Occupy(new Vehicle(VehicleType.Scooter, "Xiaomi M365", "SCT-001", true, 85));

        var repository = Substitute.For<ISpaceRepository>();
        repository.GetAllForExportAsync(5, cts.Token).Returns(new[] { space });
        var service = new SpaceService(repository, Substitute.For<IStationRepository>(), Substitute.For<IVehicleRepository>(), NullLogger<SpaceService>.Instance);

        var csv = DecodeCsv(await service.ExportCsvAsync(5, cts.Token));

        csv.Should().Contain("Estação;Código;Tipo;Veículo Permitido;Ponto de Recarga;Situação;Veículo Estacionado");
        csv.Should().Contain("Estação Norte;A-01;Shared;Todos;Sim;Ocupada;Xiaomi M365 (SCT-001)");
        await repository.Received(1).GetAllForExportAsync(5, cts.Token);
    }

    [Fact]
    public async Task VehicleService_ExportCsvAsync_ForwardsFiltersAndCustomerViewer()
    {
        using var cts = new CancellationTokenSource();
        var vehicle = new Vehicle(VehicleType.Scooter, "Xiaomi M365", "SCT-001", true, 90);
        var repository = Substitute.For<IVehicleRepository>();
        repository.GetAllForExportAsync(VehicleType.Scooter, VehicleStatus.Available, true, 42, cts.Token).Returns(new[] { vehicle });
        var service = new VehicleService(repository, NullLogger<VehicleService>.Instance);

        var csv = DecodeCsv(await service.ExportCsvAsync(VehicleType.Scooter, VehicleStatus.Available, true, 42, cts.Token));

        csv.Should().Contain("Modelo;Número de Série;Categoria;Elétrico;Bateria (%);Status;Vaga Atual");
        csv.Should().Contain("Xiaomi M365;SCT-001;Scooter;Sim;90;Available;");
        await repository.Received(1).GetAllForExportAsync(VehicleType.Scooter, VehicleStatus.Available, true, 42, cts.Token);
    }

    private static Address SampleAddress() => Address.Create("Rua A", "10", "Centro", "Curitiba", "PR", "80000123");

    private static string DecodeCsv(byte[] bytes) => Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
}
