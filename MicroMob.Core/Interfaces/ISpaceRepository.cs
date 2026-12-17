using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Models;

namespace MicroMob.Core.Interfaces;

public interface ISpaceRepository
{
    Task AddAsync(Space space);
    Task<bool> ExistsByCodeAsync(string code);
    Task<bool> ExistsByCodeExcludingIdAsync(string code, long excludedId);
    Task<(IReadOnlyCollection<Space> Items, int TotalCount)> GetAllAsync(PaginationRequest pagination, long? stationId = null);
    Task<Space?> GetByIdAsync(long id);
    Task UpdateAsync(Space space);
}
