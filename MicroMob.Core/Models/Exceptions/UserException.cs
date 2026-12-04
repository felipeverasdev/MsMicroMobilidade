namespace MicroMob.Core.Models.Exceptions;

public class UserException : DomainException
{
    public UserException()
    {
    }

    public UserException(string? message) : base(message)
    {
    }

    public UserException(string? message, string? paramName) : base(message, paramName)
    {
    }

    public UserException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
