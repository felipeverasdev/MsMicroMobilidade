using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Models.Exceptions;

namespace MicroMob.Core.Domain.Entities;

public class Vehicle : BaseEntity
{
    public long Id { get; private set; }
    public VehicleType Category { get; private set; }
    public string Model { get; private set; } = null!;
    public string SerialCode { get; private set; } = null!;
    public int? BatteryLevel { get; private set; }
    public bool IsElectric { get; private set; }
    public VehicleStatus Status { get; private set; }
    public Space? CurrentSpace { get; private set; }
    public long? CurrentUserId { get; private set; }
    public User? CurrentUser { get; private set; }

    private Vehicle()
    {
    }

    public Vehicle(
        VehicleType category,
        string model,
        string serialCode,
        bool isElectric,
        int? batteryLevel = null)
    {
        ValidateDetails(category, model, serialCode, isElectric, batteryLevel);

        Category = category;
        Model = model.Trim();
        SerialCode = serialCode.Trim().ToUpperInvariant();
        IsElectric = isElectric;
        BatteryLevel = isElectric ? batteryLevel : null;
        Status = VehicleStatus.Available;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void UpdateDetails(
        VehicleType category,
        string model,
        string serialCode,
        bool isElectric,
        int? batteryLevel = null)
    {
        if (!IsActive)
            throw new VehicleException("Não é possível atualizar um veículo excluído.");

        if (CurrentSpace is not null)
            throw new VehicleException($"Não é possível alterar os dados do veículo '{SerialCode}' enquanto ele estiver estacionado em uma vaga.");

        if (Status == VehicleStatus.InUse || CurrentUserId.HasValue)
            throw new VehicleException($"Não é possível alterar os dados do veículo '{SerialCode}' enquanto ele estiver em uso.");

        ValidateDetails(category, model, serialCode, isElectric, batteryLevel);

        Category = category;
        Model = model.Trim();
        SerialCode = serialCode.Trim().ToUpperInvariant();
        IsElectric = isElectric;
        BatteryLevel = isElectric ? batteryLevel : null;
        MarkAsUpdated();
    }

    public void ChangeStatus(VehicleStatus newStatus)
    {
        if (!IsActive)
            throw new VehicleException("Não é possível alterar o status de um veículo excluído.");

        if (!Enum.IsDefined(newStatus))
            throw new VehicleException("O status do veículo informado é inválido.", nameof(newStatus));

        if (CurrentUserId.HasValue)
            throw new VehicleException($"Não é possível alterar o status do veículo '{SerialCode}' enquanto ele estiver em uso por um cliente.");

        if (newStatus == VehicleStatus.InUse && CurrentSpace is not null)
            throw new VehicleException($"Não é possível alterar o veículo '{SerialCode}' para 'Em uso' enquanto ele estiver estacionado em uma vaga.");

        if (Status == newStatus)
            return;

        Status = newStatus;
        MarkAsUpdated();
    }

    public void Deactivate()
    {
        if (!IsActive)
            return;

        if (CurrentSpace is not null)
            throw new VehicleException($"Não é possível excluir o veículo '{SerialCode}' enquanto ele estiver estacionado em uma vaga.");

        if (Status == VehicleStatus.InUse || CurrentUserId.HasValue)
            throw new VehicleException($"Não é possível excluir o veículo '{SerialCode}' enquanto ele estiver em uso.");

        MarkAsInactive();
    }

    internal void StartUseByCustomer(long userId)
    {
        if (userId <= 0)
            throw new VehicleException("O usuário informado para retirada do veículo é inválido.", nameof(userId));

        if (!IsActive)
            throw new VehicleException($"O veículo '{SerialCode}' não está ativo.");

        if (Status != VehicleStatus.Available)
            throw new VehicleException($"O veículo '{SerialCode}' não está disponível para retirada.");

        CurrentSpace = null;
        CurrentUserId = userId;
        Status = VehicleStatus.InUse;
        MarkAsUpdated();
    }

    internal void AssignSpace(Space space)
    {
        CurrentSpace = space;

        if (Status == VehicleStatus.InUse || CurrentUserId.HasValue)
        {
            CurrentUserId = null;
            CurrentUser = null;
            Status = VehicleStatus.Available;
        }

        MarkAsUpdated();
    }

    internal void ClearSpace()
    {
        CurrentSpace = null;
        MarkAsUpdated();
    }

    private static void ValidateDetails(
        VehicleType category,
        string model,
        string serialCode,
        bool isElectric,
        int? batteryLevel)
    {
        if (!Enum.IsDefined(category))
            throw new VehicleException("A categoria do veículo informada é inválida.", nameof(category));

        if (string.IsNullOrWhiteSpace(model))
            throw new VehicleException("O modelo do veículo é obrigatório.", nameof(model));

        if (string.IsNullOrWhiteSpace(serialCode))
            throw new VehicleException("O código de série do veículo é obrigatório.", nameof(serialCode));

        if (isElectric)
        {
            if (batteryLevel is null or < 0 or > 100)
                throw new VehicleException("O nível de bateria de veículos elétricos deve estar entre 0 e 100.", nameof(batteryLevel));
        }
        else if (batteryLevel is not null)
        {
            throw new VehicleException("Veículos não elétricos não podem possuir nível de bateria.", nameof(batteryLevel));
        }
    }
}
