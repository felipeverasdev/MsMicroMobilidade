using MicroMob.Core.Domain.Entities;

namespace MicroMob.Core.Interfaces;

public interface ISpaceRepository
{
    Task AddAsync(Space space);
    Task<bool> ExistsByCodeAsync(string code);
    Task<bool> ExistsByCodeExcludingIdAsync(string code, long excludedId);
    Task<IEnumerable<Space>> GetAllAsync(long? stationId = null);
    Task<Space?> GetByIdAsync(long id);
    Task UpdateAsync(Space space);
}
