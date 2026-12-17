using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MicroMob.Infra.Data;

public class AdminSeedSettings
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public static class AdminUserSeeder
{
    public static async Task SeedAsync(
        AppDbContext context,
        IPasswordHasher passwordHasher,
        AdminSeedSettings settings,
        ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(settings.Email) || string.IsNullOrWhiteSpace(settings.Password))
        {
            logger.LogWarning("AdminSeed settings not configured; skipping root admin seed");
            return;
        }

        var rootEmail = Email.Create(settings.Email);
        var hasChanges = false;

        var demotedCount = await context.Users
            .Where(u => u.Role == UserRole.Admin && u.Email != rootEmail)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(u => u.Role, UserRole.Operator)
                .SetProperty(u => u.UpdatedAt, DateTime.UtcNow));

        if (demotedCount > 0)
        {
            logger.LogInformation("Demoted {DemotedCount} secondary Admin user(s) to Operator", demotedCount);
        }

        var rootUser = await context.Users.FirstOrDefaultAsync(u => u.Email == rootEmail);
        if (rootUser is null)
        {
            rootUser = new User(
                "Root",
                rootEmail,
                Cpf.Create("12345678909"),
                Address.Create("Sede Administrativa", "S/N", "Centro", "São Paulo", "SP", "01001000"),
                UserRole.Admin,
                passwordHasher.Hash(settings.Password));

            await context.Users.AddAsync(rootUser);
            hasChanges = true;
            logger.LogInformation("Seeded root administrator user");
        }
        else if (!passwordHasher.Verify(settings.Password, rootUser.PasswordHash))
        {
            rootUser.UpdatePasswordHash(passwordHasher.Hash(settings.Password));
            hasChanges = true;
            logger.LogInformation("Updated root administrator password hash");
        }

        if (hasChanges)
        {
            await context.SaveChangesAsync();
        }
    }
}
