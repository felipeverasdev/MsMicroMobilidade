using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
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

    public async Task<bool> ExistsBySerialCodeAsync(string serialCode, CancellationToken ct = default)
        => await _context.Vehicles.AnyAsync(v => v.SerialCode == serialCode, ct);

    public async Task<bool> ExistsBySerialCodeExcludingIdAsync(string serialCode, long excludedId, CancellationToken ct = default)
        => await _context.Vehicles.AnyAsync(v => v.SerialCode == serialCode && v.Id != excludedId, ct);

    public async Task<bool> ExistsByCurrentUserIdAsync(long userId, CancellationToken ct = default)
        => await _context.Vehicles.AnyAsync(v => v.CurrentUserId == userId, ct);

    public async Task<(IReadOnlyCollection<Vehicle> Items, int TotalCount)> GetAllAsync(PaginationRequest pagination, VehicleType? category = null,
        VehicleStatus? status = null, bool? isElectric = null, long? customerViewerId = null, string? search = null, CancellationToken ct = default)
    {
        var query = BuildFilteredQuery(category, status, isElectric, customerViewerId, search);
        var totalCount = await query.CountAsync(ct);
        var items = await query.Include(v => v.CurrentSpace).OrderByDescending(v => v.CreatedAt).ThenByDescending(v => v.Id)
            .Skip(pagination.Skip).Take(pagination.PageSize).ToListAsync(ct);
        return (items, totalCount);
    }

    public async Task<IReadOnlyCollection<Vehicle>> GetAllForExportAsync(VehicleType? category = null, VehicleStatus? status = null,
        bool? isElectric = null, string? search = null, CancellationToken ct = default)
    {
        return await BuildFilteredQuery(category, status, isElectric, null, search).Include(v => v.CurrentSpace)
            .OrderByDescending(v => v.CreatedAt).ThenByDescending(v => v.Id).ToListAsync(ct);
    }

    private IQueryable<Vehicle> BuildFilteredQuery(VehicleType? category, VehicleStatus? status, bool? isElectric, long? customerViewerId, string? search)
    {
        var query = _context.Vehicles.AsNoTracking();

        if (category.HasValue)
            query = query.Where(v => v.Category == category.Value);

        if (status.HasValue)
            query = query.Where(v => v.Status == status.Value);

        if (isElectric.HasValue)
            query = query.Where(v => v.IsElectric == isElectric.Value);

        if (customerViewerId.HasValue)
            query = query.Where(v => v.CurrentSpace != null || v.CurrentUserId == customerViewerId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(v => EF.Functions.Like(v.Model, pattern) || EF.Functions.Like(v.SerialCode, pattern));
        }

        return query;
    }

    public async Task<Vehicle?> GetByIdAsync(long id, CancellationToken ct = default) => await _context.Vehicles
            .Include(v => v.CurrentSpace).FirstOrDefaultAsync(v => v.Id == id, ct);

    public async Task<Vehicle?> GetByCurrentUserIdAsync(long userId, CancellationToken ct = default) => await _context.Vehicles
            .Include(v => v.CurrentSpace).FirstOrDefaultAsync(v => v.CurrentUserId == userId, ct);

    public async Task UpdateAsync(Vehicle vehicle)
    {
        _context.Vehicles.Update(vehicle);
        await _context.SaveChangesAsync();
    }
}
