namespace MicroMob.Core.Models.Exceptions;

public class VehicleException : DomainException
{
    public VehicleException()
    {
    }

    public VehicleException(string? message) : base(message)
    {
    }

    public VehicleException(string? message, string? paramName) : base(message, paramName)
    {
    }

    public VehicleException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
