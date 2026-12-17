using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Infra.Data;
using Microsoft.EntityFrameworkCore;

namespace MicroMob.Infra.Repositories;

public class SpaceRepository : ISpaceRepository
{
    private readonly AppDbContext _context;

    public SpaceRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Space space)
    {
        await _context.Spaces.AddAsync(space);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsByCodeAsync(string code, CancellationToken ct = default) => await _context.Spaces.AnyAsync(s => s.Code == code, ct);

    public async Task<bool> ExistsByCodeExcludingIdAsync(string code, long excludedId, CancellationToken ct = default) => await _context.Spaces
            .AnyAsync(s => s.Code == code && s.Id != excludedId, ct);

    public async Task<(IReadOnlyCollection<Space> Items, int TotalCount)> GetAllAsync(PaginationRequest pagination, long? stationId = null,
        SpaceType? spaceType = null, bool? isOccupied = null, string? search = null, CancellationToken ct = default)
    {
        var query = BuildFilteredQuery(stationId, spaceType, isOccupied, search);
        var totalCount = await query.CountAsync(ct);
        var items = await query.Include(s => s.Station).Include(s => s.ParkedVehicle).OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id)
            .Skip(pagination.Skip).Take(pagination.PageSize).ToListAsync(ct);
        return (items, totalCount);
    }

    public async Task<IReadOnlyCollection<Space>> GetAllForExportAsync(long? stationId = null, SpaceType? spaceType = null, bool? isOccupied = null,
        string? search = null, CancellationToken ct = default)
    {
        return await BuildFilteredQuery(stationId, spaceType, isOccupied, search).Include(s => s.Station).Include(s => s.ParkedVehicle)
            .OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id).ToListAsync(ct);
    }

    private IQueryable<Space> BuildFilteredQuery(long? stationId, SpaceType? spaceType, bool? isOccupied, string? search)
    {
        var query = _context.Spaces.AsNoTracking();

        if (stationId.HasValue)
            query = query.Where(s => s.StationId == stationId.Value);

        if (spaceType.HasValue)
            query = query.Where(s => s.SpaceType == spaceType.Value);

        if (isOccupied.HasValue)
            query = query.Where(s => s.IsOccupied == isOccupied.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(s => EF.Functions.Like(s.Code, pattern) || (s.Station != null && EF.Functions.Like(s.Station.Name, pattern)));
        }

        return query;
    }

    public async Task<Space?> GetByIdAsync(long id, CancellationToken ct = default) => await _context.Spaces
            .Include(s => s.Station).Include(s => s.ParkedVehicle).FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task UpdateAsync(Space space)
    {
        _context.Spaces.Update(space);
        await _context.SaveChangesAsync();
    }
}
