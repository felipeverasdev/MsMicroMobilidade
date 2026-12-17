using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Models;

namespace MicroMob.Core.Interfaces;

public interface IVehicleRepository
{
    Task AddAsync(Vehicle vehicle);
    Task<bool> ExistsBySerialCodeAsync(string serialCode, CancellationToken ct = default);
    Task<bool> ExistsBySerialCodeExcludingIdAsync(string serialCode, long excludedId, CancellationToken ct = default);
    Task<bool> ExistsByCurrentUserIdAsync(long userId, CancellationToken ct = default);
    Task<(IReadOnlyCollection<Vehicle> Items, int TotalCount)> GetAllAsync(PaginationRequest pagination, VehicleType? category = null, VehicleStatus? status = null, bool? isElectric = null, long? customerViewerId = null, string? search = null, CancellationToken ct = default);
    Task<IReadOnlyCollection<Vehicle>> GetAllForExportAsync(VehicleType? category = null, VehicleStatus? status = null, bool? isElectric = null, string? search = null, CancellationToken ct = default);
    Task<Vehicle?> GetByIdAsync(long id, CancellationToken ct = default);
    Task<Vehicle?> GetByCurrentUserIdAsync(long userId, CancellationToken ct = default);
    Task UpdateAsync(Vehicle vehicle);
}
