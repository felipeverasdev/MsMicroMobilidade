using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record CreateUserRequest(
    string FullName,
    string Email,
    string Cpf,
    AddressRequest Address,
    UserRole Role,
    string Password);

public record UpdateUserRequest(
    string FullName,
    string Email,
    AddressRequest Address,
    UserRole Role);

public record UpdateUserStatusRequest(UserStatus Status);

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

public record UserSummaryResponse(
    long Id,
    string FullName,
    string Email,
    UserRole Role);
