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

public class SpaceException : DomainException
{
    public SpaceException()
    {
    }

    public SpaceException(string? message) : base(message)
    {
    }

    public SpaceException(string? message, string? paramName) : base(message, paramName)
    {
    }

    public SpaceException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}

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
