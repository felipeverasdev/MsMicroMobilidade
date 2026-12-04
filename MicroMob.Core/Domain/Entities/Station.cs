using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Models.Exceptions;

namespace MicroMob.Core.Domain.Entities;

public class Station : BaseEntity
{
    private readonly List<Space> _spaces = [];

    public long Id { get; private set; }
    public long UserId { get; private set; }
    public User? User { get; private set; }
    public string Name { get; private set; } = null!;
    public Address Address { get; private set; } = null!;
    public string? ReferencePoint { get; private set; }
    public int TotalCapacity { get; private set; }
    public bool Is24Hours { get; private set; }
    public TimeOnly? OpeningTime { get; private set; }
    public TimeOnly? ClosingTime { get; private set; }
    public StationStatus Status { get; private set; }

    public IReadOnlyCollection<Space> Spaces => _spaces.AsReadOnly();

    public int RegisteredSpacesCount => _spaces.Count(s => s.IsActive);
    public int AvailableSpacesCount => _spaces.Count(s => s.IsActive && !s.IsOccupied);

    private Station()
    {
    }

    public Station(
        long userId,
        string name,
        Address address,
        int totalCapacity,
        bool is24Hours,
        TimeOnly? openingTime,
        TimeOnly? closingTime,
        StationStatus status,
        string? referencePoint = null)
    {
        if (userId <= 0)
            throw new StationException("A estação deve estar vinculada a um usuário válido.", nameof(userId));

        ValidateDetails(name, address, totalCapacity, is24Hours, openingTime, closingTime);
        ValidateStatus(status);

        UserId = userId;
        Name = name.Trim();
        Address = address;
        ReferencePoint = string.IsNullOrWhiteSpace(referencePoint) ? null : referencePoint.Trim();
        TotalCapacity = totalCapacity;
        Is24Hours = is24Hours;
        OpeningTime = is24Hours ? null : openingTime;
        ClosingTime = is24Hours ? null : closingTime;
        Status = status;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void AddSpace(Space space)
    {
        if (space is null)
            throw new StationException("A vaga informada é obrigatória.", nameof(space));

        if (!IsActive || Status != StationStatus.Active)
            throw new StationException("Não é possível adicionar vagas a uma estação inativa ou em manutenção.");

        if (RegisteredSpacesCount >= TotalCapacity)
            throw new StationException($"A estação '{Name}' já atingiu sua capacidade máxima de {TotalCapacity} vagas.");

        _spaces.Add(space);
        MarkAsUpdated();
    }

    public void UpdateDetails(
        string name,
        Address address,
        int totalCapacity,
        bool is24Hours,
        TimeOnly? openingTime,
        TimeOnly? closingTime,
        string? referencePoint = null)
    {
        if (!IsActive)
            throw new StationException("Não é possível atualizar uma estação excluída.");

        ValidateDetails(name, address, totalCapacity, is24Hours, openingTime, closingTime);

        if (totalCapacity < RegisteredSpacesCount)
            throw new StationException(
                $"A capacidade total ({totalCapacity}) não pode ser menor que a quantidade de vagas já cadastradas ({RegisteredSpacesCount}).",
                nameof(totalCapacity));

        Name = name.Trim();
        Address = address;
        ReferencePoint = string.IsNullOrWhiteSpace(referencePoint) ? null : referencePoint.Trim();
        TotalCapacity = totalCapacity;
        Is24Hours = is24Hours;
        OpeningTime = is24Hours ? null : openingTime;
        ClosingTime = is24Hours ? null : closingTime;
        MarkAsUpdated();
    }

    public void ChangeStatus(StationStatus newStatus)
    {
        if (!IsActive)
            throw new StationException("Não é possível alterar o status de uma estação excluída.");

        ValidateStatus(newStatus);

        if (newStatus == StationStatus.Inactive && _spaces.Any(s => s.IsActive && s.IsOccupied))
            throw new StationException("Não é possível desativar uma estação enquanto houver vagas ocupadas.");

        Status = newStatus;
        MarkAsUpdated();
    }

    public void Deactivate()
    {
        if (!IsActive)
            return;

        if (_spaces.Any(s => s.IsActive))
            throw new StationException("Não é possível excluir uma estação que ainda possui vagas ativas vinculadas.");

        Status = StationStatus.Inactive;
        MarkAsInactive();
    }

    private static void ValidateDetails(
        string name,
        Address address,
        int totalCapacity,
        bool is24Hours,
        TimeOnly? openingTime,
        TimeOnly? closingTime)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new StationException("O nome da estação é obrigatório.", nameof(name));

        if (address is null)
            throw new StationException("O endereço da estação é obrigatório.", nameof(address));

        if (totalCapacity <= 0)
            throw new StationException("A capacidade total da estação deve ser maior que zero.", nameof(totalCapacity));

        if (!is24Hours)
        {
            if (openingTime is null || closingTime is null)
                throw new StationException("Estações que não funcionam 24 horas devem informar horário de abertura e fechamento.");

            if (openingTime == closingTime)
                throw new StationException("O horário de abertura e fechamento não podem ser iguais.");
        }
    }

    private static void ValidateStatus(StationStatus status)
    {
        if (!Enum.IsDefined(status) || status == StationStatus.None)
            throw new StationException("O status da estação informado é inválido.", nameof(status));
    }
}
