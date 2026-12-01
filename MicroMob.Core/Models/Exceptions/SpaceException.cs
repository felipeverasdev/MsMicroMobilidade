namespace MicroMob.Core.Models.Exceptions;

public class SpaceException : DomainException
{
    public SpaceException()
    {
    }

    public SpaceException(string? message) : base(message)
    {
    }

    public SpaceException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
