using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Domain.Entities;

public class Space
{
    public Guid Id { get; private set; }
    public string Code { get; private set; }
    public VehicleType AllowedVehicleType { get; private set; }
    public bool HasChargingPoint { get; private set; }
    public bool IsOccupied { get; private set; }
    public VehicleType? CurrentVehicleType { get; private set; }

    public long StationId { get; private set; }
    public Station? Station {  get; private set; }

    private Space()
    {
    }

    public Space(long stationId, string code, VehicleType allowedVehicleType, bool hasChargingPoint)
    {
        if(stationId <= 0)
            throw new SpaceException("A vaga deve estar vinculada a uma estação válida.");

        if (string.IsNullOrWhiteSpace(code))
            throw new SpaceException($"O código da vaga é obrigatório.");

        Id = Guid.NewGuid();
        StationId = stationId;
        Code = code.Trim().ToUpper();
        AllowedVehicleType = allowedVehicleType;
        HasChargingPoint = hasChargingPoint;
        IsOccupied = false;
        CurrentVehicleType = null;
    }

    public void Occupy(VehicleType incomingVehicle)
    {
        if (incomingVehicle == VehicleType.Shared)
            throw new InvalidOperationException("O tipo de um veículo específico não pode ser 'Misto'.");

        if (IsOccupied)
            throw new InvalidOperationException($"A vaga {Code} já está ocupada.");

        if (AllowedVehicleType != VehicleType.Shared && AllowedVehicleType != incomingVehicle)
            throw new InvalidOperationException($"Não é possível estacionar um veículo do tipo {incomingVehicle} na vaga {Code}, apenas {AllowedVehicleType}.");

        IsOccupied = true;
        CurrentVehicleType = incomingVehicle;
    }

    public void Release()
    {
        if (!IsOccupied)
            return;

        IsOccupied = false;
        CurrentVehicleType = null;
    }

    public void UpdateDetails(string code, VehicleType allowedVehicleType, bool hasChargingPoint)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        if (IsOccupied)
            throw new InvalidOperationException($"Não é possível alterar as configurações da vaga {Code} enquanto ela estiver ocupada.");

        Code = code.Trim().ToUpper();
        AllowedVehicleType = allowedVehicleType;
        HasChargingPoint = hasChargingPoint;
    }
}

