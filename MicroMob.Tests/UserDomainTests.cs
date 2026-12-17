using FluentAssertions;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Models.Exceptions;

namespace MicroMob.Tests;

public class UserDomainTests
{
    private const string ValidCpf1 = "52998224725";
    private const string ValidPasswordHash = "$2a$11$examplehashvalueforunitestingonly";

    private static Address SampleAddress(string? complement = "Apto 42")
        => Address.Create("Av. Paulista", "1000", "Bela Vista", "São Paulo", "SP", "01310100", complement);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Email_Create_RejectsBlankValues(string? value)
    {
        var act = () => Email.Create(value!);

        act.Should().Throw<UserException>().Which.ParamName.Should().Be("email");
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("user@localhost")]
    [InlineData("user@domain.c")]
    [InlineData("user..name@domain.com")]
    [InlineData(".user@domain.com")]
    [InlineData("user.@domain.com")]
    [InlineData("user@.domain.com")]
    [InlineData("user@domain.com.")]
    [InlineData("user name@domain.com")]
    [InlineData("user@@domain.com")]
    public void Email_Create_RejectsInvalidFormats(string value)
    {
        var act = () => Email.Create(value);

        act.Should().Throw<UserException>().Which.ParamName.Should().Be("email");
    }

    [Fact]
    public void Email_Create_RejectsValueLongerThanMaxLength()
    {
        var longLocal = new string('a', Email.MaxLength);
        var act = () => Email.Create($"{longLocal}@domain.com");

        act.Should().Throw<UserException>().Which.ParamName.Should().Be("email");
    }

    [Fact]
    public void Email_Create_TrimsLowercasesAndMasksValue()
    {
        var email = Email.Create("  Maria.Silva@MicroMob.COM  ");

        email.Value.Should().Be("maria.silva@micromob.com");
        email.ToString().Should().Be("maria.silva@micromob.com");
        email.Masked.Should().Be("m***@micromob.com");
        email.Should().Be(Email.Create("maria.silva@micromob.com"));
    }

    [Fact]
    public void Email_Masked_HandlesSingleCharacterLocalPart()
    {
        var email = Email.Create("a@micromob.com");

        email.Masked.Should().Be("***@micromob.com");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Cpf_Create_RejectsBlankValues(string? value)
    {
        var act = () => Cpf.Create(value!);

        act.Should().Throw<UserException>().Which.ParamName.Should().Be("cpf");
    }

    [Theory]
    [InlineData("5299822472a")]
    [InlineData("529/982/247-25")]
    [InlineData("٥٢٩٩٨٢٢٤٧٢٥")]
    public void Cpf_Create_RejectsInvalidCharacters(string value)
    {
        var act = () => Cpf.Create(value);

        act.Should().Throw<UserException>().Which.ParamName.Should().Be("cpf");
    }

    [Theory]
    [InlineData("5299822472")]
    [InlineData("529982247250")]
    [InlineData("...---")]
    [InlineData("00000000000")]
    [InlineData("11111111111")]
    [InlineData("111.111.111-11")]
    [InlineData("99999999999")]
    public void Cpf_Create_RejectsInvalidLengthOrRepeatedDigits(string value)
    {
        var act = () => Cpf.Create(value);

        act.Should().Throw<UserException>().Which.ParamName.Should().Be("cpf");
    }

    [Theory]
    [InlineData("  52998224725  ", "52998224725", "529.982.247-25", "***.982.247-**")]
    [InlineData("529.982.247-25", "52998224725", "529.982.247-25", "***.982.247-**")]
    [InlineData("529 982 247 25", "52998224725", "529.982.247-25", "***.982.247-**")]
    [InlineData("529982247-25", "52998224725", "529.982.247-25", "***.982.247-**")]
    [InlineData("12345678901", "12345678901", "123.456.789-01", "***.456.789-**")]
    [InlineData("123.456.789-01", "12345678901", "123.456.789-01", "***.456.789-**")]
    public void Cpf_Create_AcceptsPureOrFormattedDigitsAndExposesFormattedAndMasked(
        string input,
        string expectedValue,
        string expectedFormatted,
        string expectedMasked)
    {
        var cpf = Cpf.Create(input);

        cpf.Value.Should().Be(expectedValue);
        cpf.Formatted.Should().Be(expectedFormatted);
        cpf.ToString().Should().Be(expectedFormatted);
        cpf.Masked.Should().Be(expectedMasked);
        cpf.Should().Be(Cpf.Create(expectedValue));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Jo")]
    public void User_Constructor_RejectsInvalidFullName(string? fullName)
    {
        var act = () => new User(fullName!, Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);

        act.Should().Throw<UserException>().Which.ParamName.Should().Be("fullName");
    }

    [Fact]
    public void User_Constructor_RejectsFullNameExceedingMaxLength()
    {
        var longName = new string('A', User.MaxFullNameLength + 1);
        var act = () => new User(longName, Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);

        act.Should().Throw<UserException>().Which.ParamName.Should().Be("fullName");
    }

    [Fact]
    public void User_Constructor_RejectsNullEmailCpfAddressOrBlankPasswordHash()
    {
        var actEmail = () => new User("Maria Silva", null!, Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);
        var actCpf = () => new User("Maria Silva", Email.Create("maria@micromob.com"), null!, SampleAddress(), UserRole.Customer, ValidPasswordHash);
        var actAddress = () => new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), null!, UserRole.Customer, ValidPasswordHash);
        var actPassword = () => new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, "   ");

        actEmail.Should().Throw<UserException>().Which.ParamName.Should().Be("email");
        actCpf.Should().Throw<UserException>().Which.ParamName.Should().Be("cpf");
        actAddress.Should().Throw<UserException>().Which.ParamName.Should().Be("address");
        actPassword.Should().Throw<UserException>().Which.ParamName.Should().Be("password");
    }

    [Theory]
    [InlineData((UserRole)0)]
    [InlineData((UserRole)99)]
    public void User_Constructor_RejectsInvalidRole(UserRole role)
    {
        var act = () => new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), role, ValidPasswordHash);

        act.Should().Throw<UserException>().Which.ParamName.Should().Be("role");
    }

    [Fact]
    public void User_Constructor_InitializesActiveUserWithTrimmedName()
    {
        var address = SampleAddress();
        var user = new User("  Maria Silva  ", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), address, UserRole.Customer, ValidPasswordHash);

        user.Id.Should().Be(0);
        user.FullName.Should().Be("Maria Silva");
        user.Email.Value.Should().Be("maria@micromob.com");
        user.Cpf.Value.Should().Be(ValidCpf1);
        user.Address.Should().Be(address);
        user.Role.Should().Be(UserRole.Customer);
        user.PasswordHash.Should().Be(ValidPasswordHash);
        user.Status.Should().Be(UserStatus.Active);
        user.IsActive.Should().BeTrue();
        user.UpdatedAt.Should().Be(user.CreatedAt);
    }

    [Fact]
    public void User_UpdateDetails_UpdatesMutablePropertiesAndPreservesCpf()
    {
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);
        var newEmail = Email.Create("maria.souza@micromob.com");
        var newAddress = Address.Create("Rua Augusta", "500", "Consolação", "São Paulo", "SP", "01305000");

        user.UpdateDetails("  Maria Silva Souza  ", newEmail, newAddress, UserRole.Operator);

        user.FullName.Should().Be("Maria Silva Souza");
        user.Email.Should().Be(newEmail);
        user.Address.Should().Be(newAddress);
        user.Role.Should().Be(UserRole.Operator);
        user.Cpf.Value.Should().Be(ValidCpf1);
        user.UpdatedAt.Should().BeOnOrAfter(user.CreatedAt);
    }

    [Fact]
    public void User_UpdateDetails_RejectsDeactivatedUser()
    {
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);
        user.Deactivate();

        var act = () => user.UpdateDetails("Maria Souza", Email.Create("maria@micromob.com"), SampleAddress(), UserRole.Operator);

        act.Should().Throw<UserException>();
    }

    [Fact]
    public void User_ChangeStatus_TransitionsBetweenActiveAndInactive()
    {
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);

        user.ChangeStatus(UserStatus.Inactive);
        user.Status.Should().Be(UserStatus.Inactive);
        user.IsActive.Should().BeTrue();

        user.ChangeStatus(UserStatus.Active);
        user.Status.Should().Be(UserStatus.Active);
    }

    [Fact]
    public void User_ChangeStatus_IsIdempotentWhenStatusDoesNotChange()
    {
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);
        var updatedBefore = user.UpdatedAt;

        user.ChangeStatus(UserStatus.Active);

        user.Status.Should().Be(UserStatus.Active);
        user.UpdatedAt.Should().Be(updatedBefore);
    }

    [Theory]
    [InlineData((UserStatus)0)]
    [InlineData((UserStatus)99)]
    public void User_ChangeStatus_RejectsInvalidStatus(UserStatus status)
    {
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);

        var act = () => user.ChangeStatus(status);

        act.Should().Throw<UserException>().Which.ParamName.Should().Be("status");
    }

    [Fact]
    public void User_ChangeStatus_RejectsDeactivatedUser()
    {
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);
        user.Deactivate();

        var act = () => user.ChangeStatus(UserStatus.Active);

        act.Should().Throw<UserException>();
    }

    [Fact]
    public void User_Deactivate_MarksInactiveAndIsIdempotent()
    {
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);

        user.Deactivate();
        var updatedAfterFirstDeactivate = user.UpdatedAt;

        user.IsActive.Should().BeFalse();
        user.Status.Should().Be(UserStatus.Inactive);

        user.Deactivate();
        user.UpdatedAt.Should().Be(updatedAfterFirstDeactivate);
    }

    [Fact]
    public void User_AddStation_LinksStationForActiveOperatorAndRejectsCustomer()
    {
        var operatorUser = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Operator, ValidPasswordHash);
        var customer = new User("João Silva", Email.Create("joao@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Customer, ValidPasswordHash);
        var station = new Station(1, "Estação Central", SampleAddress(), 10, true, null, null, StationStatus.Active);

        operatorUser.AddStation(station);

        operatorUser.Role.Should().Be(UserRole.Operator);
        operatorUser.Stations.Should().ContainSingle().Which.Should().BeSameAs(station);
        FluentActions.Invoking(() => customer.AddStation(station)).Should().Throw<UserException>();
    }

    [Fact]
    public void User_AddStation_RejectsAdminAndInactiveOperator()
    {
        var admin = new User("Admin User", Email.Create("admin@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Admin, ValidPasswordHash);
        var station = new Station(1, "Estação Admin", SampleAddress(), 10, true, null, null, StationStatus.Active);

        FluentActions.Invoking(() => admin.AddStation(station))
            .Should().Throw<UserException>()
            .WithMessage("*administrador principal*");

        var inactive = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Operator, ValidPasswordHash);
        inactive.ChangeStatus(UserStatus.Inactive);

        FluentActions.Invoking(() => inactive.AddStation(station)).Should().Throw<UserException>();
    }

    [Fact]
    public void User_Deactivate_RejectsWhenUserHasActiveStationsAndAllowsWhenAllStationsAreInactive()
    {
        var user = new User("Maria Silva", Email.Create("maria@micromob.com"), Cpf.Create(ValidCpf1), SampleAddress(), UserRole.Operator, ValidPasswordHash);
        var station = new Station(1, "Estação Central", SampleAddress(), 10, true, null, null, StationStatus.Active);
        user.AddStation(station);

        var actBlocked = () => user.Deactivate();
        actBlocked.Should().Throw<UserException>().WithMessage("*estações ativas vinculadas*");
        user.IsActive.Should().BeTrue();

        station.Deactivate();
        user.Deactivate();

        user.IsActive.Should().BeFalse();
        user.Status.Should().Be(UserStatus.Inactive);
    }
}
