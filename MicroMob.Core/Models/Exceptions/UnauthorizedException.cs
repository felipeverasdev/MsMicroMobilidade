namespace MicroMob.Core.Models.Exceptions;

public class UnauthorizedException : DomainException
{
    public UnauthorizedException()
    {
    }

    public UnauthorizedException(string? message) : base(message)
    {
    }

    public UnauthorizedException(string? message, string? paramName) : base(message, paramName)
    {
    }

    public UnauthorizedException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
