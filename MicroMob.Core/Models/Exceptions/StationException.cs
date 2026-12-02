namespace MicroMob.Core.Models.Exceptions;

public class StationException : DomainException
{
    public StationException()
    {
    }

    public StationException(string? message) : base(message)
    {
    }

    public StationException(string? message, string? paramName) : base(message, paramName)
    {
    }

    public StationException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
