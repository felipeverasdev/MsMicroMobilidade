using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Models.Exceptions;

namespace MicroMob.Core.Domain.Entities;

public class Space : BaseEntity
{
    public Guid Id { get; private set; }
    public string Code { get; private set; } = null!;
    public VehicleType AllowedVehicleType { get; private set; }
    public bool HasChargingPoint { get; private set; }
    public bool IsOccupied { get; private set; }
    public VehicleType? CurrentVehicleType { get; private set; }

    public long StationId { get; private set; }
    public Station? Station { get; private set; }

    private Space()
    {
    }

    public Space(long stationId, string code, VehicleType allowedVehicleType, bool hasChargingPoint)
    {
        if (stationId <= 0)
            throw new SpaceException("A vaga deve estar vinculada a uma estação válida.", nameof(stationId));

        ValidateDetails(code, allowedVehicleType, hasChargingPoint);

        Id = Guid.NewGuid();
        StationId = stationId;
        Code = code.Trim().ToUpperInvariant();
        AllowedVehicleType = allowedVehicleType;
        HasChargingPoint = hasChargingPoint;
        IsOccupied = false;
        CurrentVehicleType = null;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void Occupy(VehicleType incomingVehicle)
    {
        if (!IsActive)
            throw new SpaceException($"A vaga '{Code}' não está ativa.");

        if (Station is not null && (!Station.IsActive || Station.Status != StationStatus.Active))
            throw new SpaceException($"Não é possível ocupar a vaga '{Code}' pois a estação não está ativa.");

        if (!Enum.IsDefined(incomingVehicle))
            throw new SpaceException("O tipo de veículo informado é inválido.", nameof(incomingVehicle));

        if (incomingVehicle == VehicleType.Shared)
            throw new SpaceException("O tipo de um veículo específico não pode ser 'Shared' (Misto).", nameof(incomingVehicle));

        if (IsOccupied)
            throw new SpaceException($"A vaga '{Code}' já está ocupada.");

        if (AllowedVehicleType != VehicleType.Shared && AllowedVehicleType != incomingVehicle)
            throw new SpaceException($"Não é possível estacionar um veículo do tipo '{incomingVehicle}' na vaga '{Code}', apenas '{AllowedVehicleType}'.");

        if (incomingVehicle == VehicleType.Electric && !HasChargingPoint)
            throw new SpaceException($"A vaga '{Code}' não possui ponto de recarga instalado para veículos elétricos.");

        IsOccupied = true;
        CurrentVehicleType = incomingVehicle;
        MarkAsUpdated();
    }

    public void Release()
    {
        if (!IsOccupied)
            return;

        IsOccupied = false;
        CurrentVehicleType = null;
        MarkAsUpdated();
    }

    public void UpdateDetails(string code, VehicleType allowedVehicleType, bool hasChargingPoint)
    {
        if (!IsActive)
            throw new SpaceException($"Não é possível alterar uma vaga excluída.");

        if (IsOccupied)
            throw new SpaceException($"Não é possível alterar as configurações da vaga '{Code}' enquanto ela estiver ocupada.");

        ValidateDetails(code, allowedVehicleType, hasChargingPoint);

        Code = code.Trim().ToUpperInvariant();
        AllowedVehicleType = allowedVehicleType;
        HasChargingPoint = hasChargingPoint;
        MarkAsUpdated();
    }

    public void Deactivate()
    {
        if (!IsActive)
            return;

        if (IsOccupied)
            throw new SpaceException($"Não é possível excluir a vaga '{Code}' enquanto ela estiver ocupada.");

        MarkAsInactive();
    }

    private static void ValidateDetails(string code, VehicleType allowedVehicleType, bool hasChargingPoint)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new SpaceException("O código da vaga é obrigatório.", nameof(code));

        if (!Enum.IsDefined(allowedVehicleType))
            throw new SpaceException("O tipo de veículo permitido informado é inválido.", nameof(allowedVehicleType));

        if (allowedVehicleType == VehicleType.Electric && !hasChargingPoint)
            throw new SpaceException("Uma vaga exclusiva para veículos elétricos deve possuir ponto de recarga.", nameof(hasChargingPoint));
    }
}
