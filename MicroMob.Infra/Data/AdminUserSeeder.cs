using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MicroMob.Infra.Data;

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

        var otherAdmins = await context.Users
            .Where(u => u.Role == UserRole.Admin && u.Email != rootEmail)
            .ToListAsync();

        foreach (var admin in otherAdmins)
        {
            admin.UpdateDetails(admin.FullName, admin.Email, admin.Address, UserRole.Operator);
            hasChanges = true;
            logger.LogInformation("Demoted user {UserId} from Admin to Operator", admin.Id);
        }

        var rootExists = await context.Users.AnyAsync(u => u.Email == rootEmail);
        if (!rootExists)
        {
            var rootUser = new User(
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

        if (hasChanges)
        {
            await context.SaveChangesAsync();
        }
    }
}
