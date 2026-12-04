using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record UserResponse(
    long Id,
    string FullName,
    string Email,
    string Cpf,
    AddressResponse Address,
    UserRole Role,
    UserStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);
