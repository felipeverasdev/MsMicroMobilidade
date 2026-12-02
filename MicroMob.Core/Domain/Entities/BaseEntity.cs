namespace MicroMob.Core.Domain.Entities;

public abstract class BaseEntity
{
    public bool IsActive { get; protected set; } = true;
    public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; protected set; } = DateTime.UtcNow;

    protected void MarkAsUpdated()
    {
        UpdatedAt = DateTime.UtcNow;
    }

    protected void MarkAsInactive()
    {
        IsActive = false;
        MarkAsUpdated();
    }
}
