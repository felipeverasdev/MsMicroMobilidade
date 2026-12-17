using System.ComponentModel;

namespace MicroMob.Core.Domain.Enums;

public enum SpaceType
{
    [Description("Normal")]
    Normal = 1,

    [Description("Compartilhada")]
    Shared = 2
}
