using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Interfaces;
using MicroMob.Infra.Data;
using Microsoft.EntityFrameworkCore;

namespace MicroMob.Infra.Repositories;

public class StationRepository : IStationRepository
{
    private readonly AppDbContext _context;

    public StationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Station station)
    {
        await _context.Stations.AddAsync(station);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsByNameAsync(string name)
        => await _context.Stations
            .AnyAsync(s => s.Name.ToLower() == name.ToLower());

    public async Task<bool> ExistsByNameExcludingIdAsync(string name, long excludedId)
        => await _context.Stations
            .AnyAsync(s => s.Name.ToLower() == name.ToLower() && s.Id != excludedId);

    public async Task<IEnumerable<Station>> GetAllAsync()
        => await _context.Stations
            .Include(s => s.Spaces)
            .AsNoTracking()
            .ToListAsync();

    public async Task<Station?> GetByIdWithSpacesAsync(long id)
        => await _context.Stations
            .Include(s => s.Spaces)
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task UpdateAsync(Station station)
    {
        _context.Stations.Update(station);
        await _context.SaveChangesAsync();
    }
}
