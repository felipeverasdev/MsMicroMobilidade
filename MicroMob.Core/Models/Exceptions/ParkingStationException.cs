namespace MicroMob.Core.Models.Exceptions;

public class ParkingStationException : DomainException
{
    public ParkingStationException()
    {
    }

    public ParkingStationException(string? message) : base(message)
    {
    }

    public ParkingStationException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
