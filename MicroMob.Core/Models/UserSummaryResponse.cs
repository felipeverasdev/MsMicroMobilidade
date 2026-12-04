using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record UserSummaryResponse(
    long Id,
    string FullName,
    string Email,
    UserRole Role);
