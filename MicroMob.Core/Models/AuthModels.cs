using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record LoginRequest(string Email, string Password);

public record LoginResponse(
    string AccessToken,
    string FullName,
    string Email,
    UserRole Role,
    long UserId = 0);
