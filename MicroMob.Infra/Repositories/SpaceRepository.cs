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

    public async Task<bool> ExistsByCodeAsync(string code)
    {
        return await _context.Spaces
            .AnyAsync(s => s.Code == code);
    }

    public async Task<bool> ExistsByCodeExcludingIdAsync(string code, long excludedId)
    {
        return await _context.Spaces
            .AnyAsync(s => s.Code == code && s.Id != excludedId);
    }

    public async Task<(IReadOnlyCollection<Space> Items, int TotalCount)> GetAllAsync(PaginationRequest pagination, long? stationId = null)
    {
        var query = _context.Spaces.AsNoTracking();

        if (stationId.HasValue)
            query = query.Where(s => s.StationId == stationId.Value);

        var totalCount = await query.CountAsync();

        var items = await query
            .Include(s => s.ParkedVehicle)
            .OrderByDescending(s => s.CreatedAt)
            .ThenByDescending(s => s.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<Space?> GetByIdAsync(long id)
    {
        return await _context.Spaces
            .Include(s => s.Station)
            .Include(s => s.ParkedVehicle)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task UpdateAsync(Space space)
    {
        _context.Spaces.Update(space);
        await _context.SaveChangesAsync();
    }
}
