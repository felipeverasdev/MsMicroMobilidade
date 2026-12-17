using System.ComponentModel;

namespace MicroMob.Core.Domain.Enums;

public enum UserRole
{
    [Description("Cliente")]
    Customer = 1,

    [Description("Operador")]
    Operator = 2,

    [Description("Administrador")]
    Admin = 3
}

public enum UserStatus
{
    [Description("Ativo")]
    Active = 1,

    [Description("Inativo")]
    Inactive = 2
}
