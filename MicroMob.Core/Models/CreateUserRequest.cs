using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record CreateUserRequest(
    string FullName,
    string Email,
    string Cpf,
    AddressRequest Address,
    UserRole Role,
    string Password);
