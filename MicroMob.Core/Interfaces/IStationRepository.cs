using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Models;

namespace MicroMob.Core.Interfaces;

public interface IStationRepository
{
    Task AddAsync(Station station);
    Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default);
    Task<bool> ExistsByNameExcludingIdAsync(string name, long excludedId, CancellationToken ct = default);
    Task<(IReadOnlyCollection<Station> Items, int TotalCount)> GetAllAsync(PaginationRequest pagination, StationStatus? status = null,
        string? search = null, bool? hasAvailableSpaces = null, bool? hasOccupiedSpaces = null, CancellationToken ct = default);
    Task<IReadOnlyCollection<Station>> GetAllForExportAsync(StationStatus? status = null, string? search = null, bool? hasAvailableSpaces = null,
        bool? hasOccupiedSpaces = null, CancellationToken ct = default);
    Task<Station?> GetByIdWithSpacesAsync(long id, CancellationToken ct = default);
    Task UpdateAsync(Station station);
}
