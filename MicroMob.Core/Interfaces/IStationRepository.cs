using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Models;

namespace MicroMob.Core.Interfaces;

public interface IStationRepository
{
    Task AddAsync(Station station);
    Task<bool> ExistsByNameAsync(string name);
    Task<bool> ExistsByNameExcludingIdAsync(string name, long excludedId);
    Task<(IReadOnlyCollection<Station> Items, int TotalCount)> GetAllAsync(PaginationRequest pagination);
    Task<Station?> GetByIdWithSpacesAsync(long id);
    Task UpdateAsync(Station station);
}
