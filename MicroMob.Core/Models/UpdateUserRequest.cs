using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record UpdateUserRequest(
    string FullName,
    string Email,
    AddressRequest Address,
    UserRole Role);
