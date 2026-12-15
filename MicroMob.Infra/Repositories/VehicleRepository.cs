using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Infra.Data;
using Microsoft.EntityFrameworkCore;

namespace MicroMob.Infra.Repositories;

public class VehicleRepository : IVehicleRepository
{
    private readonly AppDbContext _context;

    public VehicleRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Vehicle vehicle)
    {
        await _context.Vehicles.AddAsync(vehicle);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsBySerialCodeAsync(string serialCode)
        => await _context.Vehicles.AnyAsync(v => v.SerialCode == serialCode);

    public async Task<bool> ExistsBySerialCodeExcludingIdAsync(string serialCode, long excludedId)
        => await _context.Vehicles.AnyAsync(v => v.SerialCode == serialCode && v.Id != excludedId);

    public async Task<IEnumerable<Vehicle>> GetAllAsync(
        VehicleType? category = null,
        VehicleStatus? status = null,
        bool? isElectric = null)
    {
        var query = _context.Vehicles
            .Include(v => v.CurrentSpace)
            .AsNoTracking();

        if (category.HasValue)
            query = query.Where(v => v.Category == category.Value);

        if (status.HasValue)
            query = query.Where(v => v.Status == status.Value);

        if (isElectric.HasValue)
            query = query.Where(v => v.IsElectric == isElectric.Value);

        return await query.ToListAsync();
    }

    public async Task<Vehicle?> GetByIdAsync(long id)
        => await _context.Vehicles
            .Include(v => v.CurrentSpace)
            .FirstOrDefaultAsync(v => v.Id == id);

    public async Task UpdateAsync(Vehicle vehicle)
    {
        _context.Vehicles.Update(vehicle);
        await _context.SaveChangesAsync();
    }
}
