namespace MicroMob.Core.Models.Exceptions;

public class ForbiddenException : DomainException
{
    public ForbiddenException()
    {
    }

    public ForbiddenException(string? message) : base(message)
    {
    }

    public ForbiddenException(string? message, string? paramName) : base(message, paramName)
    {
    }

    public ForbiddenException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
