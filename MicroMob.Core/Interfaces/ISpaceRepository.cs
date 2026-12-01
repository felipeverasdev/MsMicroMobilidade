using MicroMob.Core.Domain.Entities;

namespace MicroMob.Core.Interfaces;

public interface ISpaceRepository
{
    Task AddAsync(Space parkingSpace);
    Task<bool> ExistsByCodeAsync(string code);
    Task<IEnumerable<Space>> GetAllAsync();
    Task<Space?> GetByIdAsync(Guid id);
    Task UpdateAsync(Space parkingSpace);
    Task<bool> ExistsByCodeExcludingIdAsync(string code, Guid excludedId);
    Task DeleteAsync(Guid id);
}
