namespace MicroMob.Core.Models.Exceptions;

public class NotFoundException : DomainException
{
    public NotFoundException()
    {
    }

    public NotFoundException(string? message) : base(message)
    {
    }

    public NotFoundException(string? message, string? paramName) : base(message, paramName)
    {
    }

    public NotFoundException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
