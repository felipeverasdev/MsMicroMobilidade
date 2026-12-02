using System.ComponentModel;

namespace MicroMob.Core.Domain.Enums;

public enum StationStatus
{
    None = 0,

    [Description("Ativa")]
    Active = 1,

    [Description("Em manutenção")]
    Maintenance = 2,

    [Description("Desativada")]
    Inactive = 3
}
