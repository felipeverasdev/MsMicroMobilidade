using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Models.Exceptions;

namespace MicroMob.Core.Domain.Entities;

public class Space : BaseEntity
{
    public long Id { get; private set; }
    public string Code { get; private set; } = null!;
    public SpaceType SpaceType { get; private set; }
    public VehicleType? AllowedVehicleType { get; private set; }
    public bool HasChargingPoint { get; private set; }
    public bool IsOccupied { get; private set; }
    public long? ParkedVehicleId { get; private set; }
    public Vehicle? ParkedVehicle { get; private set; }

    public long StationId { get; private set; }
    public Station? Station { get; private set; }

    private Space()
    {
    }

    public Space(
        long stationId,
        string code,
        SpaceType spaceType,
        VehicleType? allowedVehicleType,
        bool hasChargingPoint)
    {
        if (stationId <= 0)
            throw new SpaceException("A vaga deve estar vinculada a uma estação válida.", nameof(stationId));

        ValidateDetails(code, spaceType, allowedVehicleType);

        StationId = stationId;
        Code = code.Trim().ToUpperInvariant();
        SpaceType = spaceType;
        AllowedVehicleType = spaceType == SpaceType.Shared ? null : allowedVehicleType;
        HasChargingPoint = hasChargingPoint;
        IsOccupied = false;
        ParkedVehicleId = null;
        ParkedVehicle = null;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void Occupy(Vehicle vehicle)
    {
        if (vehicle is null)
            throw new SpaceException("O veículo informado é obrigatório.", nameof(vehicle));

        if (!IsActive)
            throw new SpaceException($"A vaga '{Code}' não está ativa.");

        if (Station is not null && (!Station.IsActive || Station.Status != StationStatus.Active))
            throw new SpaceException($"Não é possível ocupar a vaga '{Code}' pois a estação não está ativa.");

        if (!vehicle.IsActive)
            throw new SpaceException($"O veículo '{vehicle.SerialCode}' não está ativo.");

        if (vehicle.CurrentSpace is not null)
            throw new SpaceException($"O veículo '{vehicle.SerialCode}' já está estacionado na vaga '{vehicle.CurrentSpace.Code}'.");

        if (IsOccupied)
            throw new SpaceException($"A vaga '{Code}' já está ocupada.");

        if (SpaceType == SpaceType.Normal && AllowedVehicleType != vehicle.Category)
            throw new SpaceException($"Não é possível estacionar um veículo do tipo '{vehicle.Category}' na vaga '{Code}', apenas '{AllowedVehicleType}'.");

        if (vehicle.IsElectric && !HasChargingPoint)
            throw new SpaceException($"A vaga '{Code}' não possui ponto de recarga instalado para veículos elétricos.");

        IsOccupied = true;
        ParkedVehicle = vehicle;
        ParkedVehicleId = vehicle.Id;
        vehicle.AssignSpace(this);
        MarkAsUpdated();
    }

    public void Release()
    {
        if (!IsOccupied)
            return;

        ParkedVehicle?.ClearSpace();
        IsOccupied = false;
        ParkedVehicle = null;
        ParkedVehicleId = null;
        MarkAsUpdated();
    }

    public void ReleaseForCustomer(long customerId)
    {
        if (customerId <= 0)
            throw new SpaceException("O cliente informado é inválido.", nameof(customerId));

        if (!IsActive)
            throw new SpaceException($"A vaga '{Code}' não está ativa.");

        if (Station is not null && (!Station.IsActive || Station.Status != StationStatus.Active))
            throw new SpaceException($"Não é possível retirar um veículo da vaga '{Code}' pois a estação não está ativa.");

        if (!IsOccupied || ParkedVehicle is null)
            throw new SpaceException($"A vaga '{Code}' já está livre.");

        if (!ParkedVehicle.IsActive || ParkedVehicle.Status != VehicleStatus.Available)
            throw new SpaceException($"O veículo '{ParkedVehicle.SerialCode}' não está disponível para retirada.");

        ParkedVehicle.StartUseByCustomer(customerId);
        IsOccupied = false;
        ParkedVehicle = null;
        ParkedVehicleId = null;
        MarkAsUpdated();
    }

    public void UpdateDetails(
        string code,
        SpaceType spaceType,
        VehicleType? allowedVehicleType,
        bool hasChargingPoint)
    {
        if (!IsActive)
            throw new SpaceException("Não é possível alterar uma vaga excluída.");

        if (IsOccupied)
            throw new SpaceException($"Não é possível alterar as configurações da vaga '{Code}' enquanto ela estiver ocupada.");

        ValidateDetails(code, spaceType, allowedVehicleType);

        Code = code.Trim().ToUpperInvariant();
        SpaceType = spaceType;
        AllowedVehicleType = spaceType == SpaceType.Shared ? null : allowedVehicleType;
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

    private static void ValidateDetails(
        string code,
        SpaceType spaceType,
        VehicleType? allowedVehicleType)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new SpaceException("O código da vaga é obrigatório.", nameof(code));

        if (!Enum.IsDefined(spaceType))
            throw new SpaceException("O tipo da vaga informado é inválido.", nameof(spaceType));

        if (spaceType == SpaceType.Normal)
        {
            if (allowedVehicleType is null || !Enum.IsDefined(allowedVehicleType.Value))
                throw new SpaceException("Uma vaga normal deve informar um tipo de veículo permitido válido.", nameof(allowedVehicleType));
        }
    }
}
