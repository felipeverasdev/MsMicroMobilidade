using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;

namespace MicroMob.Core.Interfaces;

public interface IUserRepository
{
    Task AddAsync(User user);
    Task<bool> ExistsByEmailAsync(Email email);
    Task<bool> ExistsByEmailExcludingIdAsync(Email email, Guid excludedId);
    Task<bool> ExistsByCpfAsync(Cpf cpf);
    Task<IEnumerable<User>> GetAllAsync(UserRole? role = null, UserStatus? status = null);
    Task<User?> GetByIdAsync(Guid id);
    Task UpdateAsync(User user);
}
