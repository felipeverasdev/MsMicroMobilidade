using MicroMob.Core.Domain.Entities;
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
        CancellationToken ct = default)
    {
        var query = _context.Spaces.AsNoTracking();

        if (stationId.HasValue)
            query = query.Where(s => s.StationId == stationId.Value);

        var totalCount = await query.CountAsync(ct);

        var items = await query.Include(s => s.ParkedVehicle).OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id)
            .Skip(pagination.Skip).Take(pagination.PageSize).ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<IReadOnlyCollection<Space>> GetAllForExportAsync(long? stationId = null, CancellationToken ct = default)
    {
        var query = _context.Spaces.AsNoTracking();

        if (stationId.HasValue)
            query = query.Where(s => s.StationId == stationId.Value);

        return await query.Include(s => s.Station).Include(s => s.ParkedVehicle).OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id).ToListAsync(ct);
    }

    public async Task<Space?> GetByIdAsync(long id, CancellationToken ct = default) => await _context.Spaces
            .Include(s => s.Station).Include(s => s.ParkedVehicle).FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task UpdateAsync(Space space)
    {
        _context.Spaces.Update(space);
        await _context.SaveChangesAsync();
    }
}
