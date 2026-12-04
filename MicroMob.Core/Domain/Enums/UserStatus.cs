using System.ComponentModel;

namespace MicroMob.Core.Domain.Enums;

public enum UserStatus
{
    [Description("Ativo")]
    Active = 1,

    [Description("Inativo")]
    Inactive = 2
}
