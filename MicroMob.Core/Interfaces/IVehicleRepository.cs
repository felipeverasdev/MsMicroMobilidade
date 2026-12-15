using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Interfaces;

public interface IVehicleRepository
{
    Task AddAsync(Vehicle vehicle);
    Task<bool> ExistsBySerialCodeAsync(string serialCode);
    Task<bool> ExistsBySerialCodeExcludingIdAsync(string serialCode, long excludedId);
    Task<IEnumerable<Vehicle>> GetAllAsync(VehicleType? category = null, VehicleStatus? status = null, bool? isElectric = null);
    Task<Vehicle?> GetByIdAsync(long id);
    Task UpdateAsync(Vehicle vehicle);
}
