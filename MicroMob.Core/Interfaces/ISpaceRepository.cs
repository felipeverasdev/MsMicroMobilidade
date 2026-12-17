using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Models;

namespace MicroMob.Core.Interfaces;

public interface ISpaceRepository
{
    Task AddAsync(Space space);
    Task<bool> ExistsByCodeAsync(string code, CancellationToken ct = default);
    Task<bool> ExistsByCodeExcludingIdAsync(string code, long excludedId, CancellationToken ct = default);
    Task<(IReadOnlyCollection<Space> Items, int TotalCount)> GetAllAsync(PaginationRequest pagination, long? stationId = null, SpaceType? spaceType = null, bool? isOccupied = null, string? search = null, CancellationToken ct = default);
    Task<IReadOnlyCollection<Space>> GetAllForExportAsync(long? stationId = null, SpaceType? spaceType = null, bool? isOccupied = null, string? search = null, CancellationToken ct = default);
    Task<Space?> GetByIdAsync(long id, CancellationToken ct = default);
    Task UpdateAsync(Space space);
}
