using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Models.Exceptions;

namespace MicroMob.Core.Domain.Entities;

public class Station
{
    private readonly List<Space> _parkingSpaces = [];

    public long Id { get; private set; }
    public string Name { get; private set; }
    public Address StationAddress { get; private set; }
    public string? ReferencePoint { get; private set; }
    public int TotalCapacity { get; private set; }
    public bool Is24Hours { get; private set; }
    public TimeOnly? OpeningTime { get; private set; }
    public TimeOnly? ClosingTime { get; private set; }
    public StationStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public IReadOnlyCollection<Space> ParkingSpaces => _parkingSpaces.AsReadOnly();

    public Station()
    {
    }

    public Station(string name, Address stationAddress, int totalCapacity, bool is24Hours, TimeOnly? openingTime, TimeOnly? closingTime, StationStatus status, string? referencePoint = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new StationException("O nome da estação é obrigatório.", nameof(name));

        if(totalCapacity <= 0)
            throw new StationException("A capacidade total da estação deve ser maior que zero.", nameof(totalCapacity));

        if (!is24Hours && (openingTime == null || closingTime == null))
            throw new StationException("Estações que não funcionam 24 horas devem informar horário de abertura e fechamento.");

        Name = name.Trim();
        StationAddress = stationAddress ?? throw new ArgumentNullException(nameof(stationAddress));
        ReferencePoint = referencePoint?.Trim();
        TotalCapacity = totalCapacity;
        Is24Hours = is24Hours;
        OpeningTime = is24Hours ? null : openingTime;
        ClosingTime = is24Hours ? null : closingTime;
        Status = status;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddSpace(Space space)
    {
        if (Status != StationStatus.Active)
            throw new StationException("Não é possível adicionar vagas a uma estação inativa ou em manutenção.");

        if (_parkingSpaces.Count >= TotalCapacity)
            throw new StationException($"A estação '{Name}' já atingiu sua capacidade máxima de {TotalCapacity} vagas.");

        _parkingSpaces.Add(space);
    }

    public void ChangeStatus(StationStatus newStatus)
    {
        if (newStatus == StationStatus.Inactive && _parkingSpaces.Any(s => s.IsOccupied))
            throw new StationException("Não é possível desativar uma estação enquanto houver vagas ocupadas.");

        Status = newStatus;
    }

    public int RegisteredSpacesCount()
    {
        return _parkingSpaces.Count;
    }

    public int AvailableSpacesCount()
    {
        return _parkingSpaces.Count(s => !s.IsOccupied);
    }
}
