using System.ComponentModel;

namespace MicroMob.Core.Domain.Enums;

public enum VehicleType
{
    Bicycle = 1,
    Scooter = 2
}

public enum VehicleStatus
{
    [Description("Disponível")]
    Available = 1,

    [Description("Reservado")]
    Reserved = 2,

    [Description("Em uso")]
    InUse = 3,

    [Description("Em manutenção")]
    Maintenance = 4
}
