using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Domain.Entities;

public class ParkingSpace
{
    public Guid Id { get; private set; }
    public string Code { get; private set; }
    public VehicleType AllowedVehicleType { get; private set; }
    public bool HasChargingPoint { get; private set; }
    public bool IsOccupied { get; private set; }
    public VehicleType? CurrentVehicleType { get; private set; }

    public long ParkingStationId { get; private set; }
    public ParkingStation? ParkingStation {  get; private set; }

    private ParkingSpace()
    {

    }

    public ParkingSpace(long parkingStationId, string code, VehicleType allowedVehicleType, bool hasChargingPoint)
    {
        if(parkingStationId <= 0)
            throw new ParkingSpaceException("A vaga deve estar vinculada a uma estação válida.");

        if (string.IsNullOrWhiteSpace(code))
            throw new ParkingSpaceException($"O código da vaga é obrigatório.");

        Id = Guid.NewGuid();
        ParkingStationId = parkingStationId;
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

