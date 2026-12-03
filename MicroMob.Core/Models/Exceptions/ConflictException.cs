namespace MicroMob.Core.Models.Exceptions;

public class ConflictException : DomainException
{
    public ConflictException()
    {
    }

    public ConflictException(string? message) : base(message)
    {
    }

    public ConflictException(string? message, string? paramName) : base(message, paramName)
    {
    }

    public ConflictException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
