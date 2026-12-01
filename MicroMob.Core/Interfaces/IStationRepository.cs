using MicroMob.Core.Domain.Entities;

namespace MicroMob.Core.Interfaces;

public interface IStationRepository
{
    Task AddAsync(Station station);
    Task AddSpaceAsync(Space space);
    Task<bool> ExistsByNameAsync(string name);
    Task<IEnumerable<Station>> GetAllAsync();
    Task<Station?> GetByIdWithSpacesAsync(long id);
    Task UpdateAsync(Station station);
    Task DeleteAsync(long id);
}
