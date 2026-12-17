using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Models;

namespace MicroMob.Core.Interfaces;

public interface IUserRepository
{
    Task AddAsync(User user);
    Task<bool> ExistsByEmailAsync(Email email, CancellationToken ct = default);
    Task<bool> ExistsByEmailExcludingIdAsync(Email email, long excludedId, CancellationToken ct = default);
    Task<bool> ExistsByCpfAsync(Cpf cpf, CancellationToken ct = default);
    Task<(IReadOnlyCollection<User> Items, int TotalCount)> GetAllAsync(PaginationRequest pagination, UserRole? role = null, UserStatus? status = null, string? search = null, CancellationToken ct = default);
    Task<IReadOnlyCollection<User>> GetAllForExportAsync(UserRole? role = null, UserStatus? status = null, string? search = null, CancellationToken ct = default);
    Task<User?> GetByIdAsync(long id, CancellationToken ct = default);
    Task<User?> GetByIdWithStationsAsync(long id, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(Email email, CancellationToken ct = default);
    Task UpdateAsync(User user);
}
