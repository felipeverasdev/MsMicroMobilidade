using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Models.Exceptions;

namespace MicroMob.Core.Domain.Entities;

public class User : BaseEntity
{
    public const int MinFullNameLength = 3;
    public const int MaxFullNameLength = 150;
    public const int MinPasswordLength = 6;

    private readonly List<Station> _stations = [];

    public long Id { get; private set; }
    public string FullName { get; private set; } = null!;
    public Email Email { get; private set; } = null!;
    public Cpf Cpf { get; private set; } = null!;
    public Address Address { get; private set; } = null!;
    public UserRole Role { get; private set; }
    public UserStatus Status { get; private set; }
    public string PasswordHash { get; private set; } = null!;

    public IReadOnlyCollection<Station> Stations => _stations.AsReadOnly();

    private User()
    {
    }

    public User(
        string fullName,
        Email email,
        Cpf cpf,
        Address address,
        UserRole role,
        string passwordHash)
    {
        ValidateDetails(fullName, email, address, role);

        if (cpf is null)
            throw new UserException("O CPF do usuário é obrigatório.", nameof(cpf));

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new UserException("A senha do usuário é obrigatória.", "password");

        FullName = fullName.Trim();
        Email = email;
        Cpf = cpf;
        Address = address;
        Role = role;
        PasswordHash = passwordHash;
        Status = UserStatus.Active;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void AddStation(Station station)
    {
        if (station is null)
            throw new UserException("A estação informada é obrigatória.", nameof(station));

        if (!IsActive || Status != UserStatus.Active)
            throw new UserException("Apenas usuários ativos podem criar ou gerenciar estações.");

        if (Role == UserRole.Admin)
            throw new UserException("O administrador principal não pode ser vinculado a estações.");

        if (Role != UserRole.Operator)
            throw new UserException("Apenas operadores ativos podem ser vinculados a estações.");

        _stations.Add(station);
        MarkAsUpdated();
    }

    public void PromoteToOperator()
    {
        if (!IsActive || Status != UserStatus.Active)
            throw new UserException("Apenas usuários ativos podem ser promovidos a operador.");

        if (Role == UserRole.Customer)
        {
            Role = UserRole.Operator;
            MarkAsUpdated();
        }
    }

    public void UpdateDetails(string fullName, Email email, Address address, UserRole role)
    {
        if (!IsActive)
            throw new UserException("Não é possível atualizar um usuário excluído.");

        ValidateDetails(fullName, email, address, role);

        if (Role == UserRole.Admin && role != UserRole.Admin)
            throw new UserException("Não é possível alterar o perfil do administrador principal.", nameof(role));

        if (Role != UserRole.Admin && role == UserRole.Admin)
            throw new UserException("Não é permitido atribuir o perfil de administrador.", nameof(role));

        FullName = fullName.Trim();
        Email = email;
        Address = address;
        Role = role;
        MarkAsUpdated();
    }

    public void ChangeStatus(UserStatus newStatus)
    {
        if (!IsActive)
            throw new UserException("Não é possível alterar o status de um usuário excluído.");

        ValidateStatus(newStatus);

        if (Role == UserRole.Admin && newStatus != UserStatus.Active)
            throw new UserException("Não é possível desativar a conta do administrador principal.");

        if (Status == newStatus)
            return;

        Status = newStatus;
        MarkAsUpdated();
    }

    public void UpdatePasswordHash(string passwordHash)
    {
        if (!IsActive)
            throw new UserException("Não é possível atualizar a senha de um usuário excluído.");

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new UserException("A senha do usuário é obrigatória.", "password");

        PasswordHash = passwordHash;
        MarkAsUpdated();
    }

    public void Deactivate()
    {
        if (!IsActive)
            return;

        if (Role == UserRole.Admin)
            throw new UserException("Não é possível excluir a conta do administrador principal.");

        if (_stations.Any(s => s.IsActive))
            throw new UserException("Não é possível excluir um usuário que ainda possui estações ativas vinculadas.");

        Status = UserStatus.Inactive;
        MarkAsInactive();
    }

    private static void ValidateDetails(string fullName, Email email, Address address, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new UserException("O nome completo do usuário é obrigatório.", nameof(fullName));

        var trimmedName = fullName.Trim();
        if (trimmedName.Length < MinFullNameLength || trimmedName.Length > MaxFullNameLength)
            throw new UserException(
                $"O nome completo do usuário deve conter entre {MinFullNameLength} e {MaxFullNameLength} caracteres.",
                nameof(fullName));

        if (email is null)
            throw new UserException("O e-mail do usuário é obrigatório.", nameof(email));

        if (address is null)
            throw new UserException("O endereço do usuário é obrigatório.", nameof(address));

        if (!Enum.IsDefined(role))
            throw new UserException("O perfil do usuário informado é inválido.", nameof(role));
    }

    private static void ValidateStatus(UserStatus status)
    {
        if (!Enum.IsDefined(status))
            throw new UserException("O status do usuário informado é inválido.", nameof(status));
    }
}
