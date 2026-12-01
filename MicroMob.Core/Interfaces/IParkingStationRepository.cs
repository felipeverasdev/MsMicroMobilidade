using MicroMob.Core.Domain.Entities;

namespace MicroMob.Core.Interfaces;

public class IParkingStationRepository
{
    Task AddAsync(ParkingStation station);
    Task<bool> ExistsByNameAsync(string name);
    Task<IEnumerable<ParkingStation>> GetAllAsync();
    Task<ParkingStation?> GetByIdWithSpacesAsync(long id);
    Task UpdateAsync(ParkingStation station);
    Task DeleteAsync(long id);
}
