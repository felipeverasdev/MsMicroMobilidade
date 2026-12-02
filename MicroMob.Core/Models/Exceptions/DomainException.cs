namespace MicroMob.Core.Models.Exceptions;

public abstract class DomainException : Exception
{
    public string? ParamName { get; }

    protected DomainException()
    {
    }

    protected DomainException(string? message) : base(message)
    {
    }

    protected DomainException(string? message, string? paramName) : base(message)
    {
        ParamName = paramName;
    }

    protected DomainException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
