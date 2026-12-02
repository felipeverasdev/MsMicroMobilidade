using MicroMob.Core.Domain.Entities;

namespace MicroMob.Core.Interfaces;

public interface IStationRepository
{
    Task AddAsync(Station station);
    Task<bool> ExistsByNameAsync(string name);
    Task<bool> ExistsByNameExcludingIdAsync(string name, long excludedId);
    Task<IEnumerable<Station>> GetAllAsync();
    Task<Station?> GetByIdWithSpacesAsync(long id);
    Task UpdateAsync(Station station);
}
