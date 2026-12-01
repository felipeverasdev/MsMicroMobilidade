using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Interfaces;
using MicroMob.Infra.Data;
using Microsoft.EntityFrameworkCore;

namespace MicroMob.Infra.Repositories;

public class EfParkingSpaceRepository : IParkingSpaceRepository
{
    private readonly AppDbContext _context;

    public EfParkingSpaceRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(ParkingSpace parkingSpace)
    {
        await _context.ParkingSpaces.AddAsync(parkingSpace);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsByCodeAsync(string code)
    {
        return await _context.ParkingSpaces
            .AnyAsync(s => s.Code == code);
    }

    public async Task<IEnumerable<ParkingSpace>> GetAllAsync()
    {
        return await _context.ParkingSpaces
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<ParkingSpace?> GetByIdAsync(Guid id)
    {
        return await _context.ParkingSpaces
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task UpdateAsync(ParkingSpace parkingSpace)
    {
        _context.ParkingSpaces.Update(parkingSpace);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsByCodeExcludingIdAsync(string code, Guid excludedId)
    {
        return await _context.ParkingSpaces
            .AnyAsync(s => s.Code == code && s.Id != excludedId);
    }

    public async Task DeleteAsync(Guid id)
    {
        await _context.ParkingSpaces
            .Where(s => s.Id == id)
            .ExecuteDeleteAsync();
    }
}