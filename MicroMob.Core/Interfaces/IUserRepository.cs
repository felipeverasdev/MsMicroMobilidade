using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;

namespace MicroMob.Core.Interfaces;

public interface IUserRepository
{
    Task AddAsync(User user);
    Task<bool> ExistsByEmailAsync(Email email);
    Task<bool> ExistsByEmailExcludingIdAsync(Email email, long excludedId);
    Task<bool> ExistsByCpfAsync(Cpf cpf);
    Task<IEnumerable<User>> GetAllAsync(UserRole? role = null, UserStatus? status = null);
    Task<User?> GetByIdAsync(long id);
    Task<User?> GetByIdWithStationsAsync(long id);
    Task<User?> GetByEmailAsync(Email email);
    Task UpdateAsync(User user);
}
