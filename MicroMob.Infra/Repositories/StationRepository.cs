using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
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

    public async Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default) => await _context.Stations
            .AnyAsync(s => s.Name.ToLower() == name.ToLower(), ct);

    public async Task<bool> ExistsByNameExcludingIdAsync(string name, long excludedId, CancellationToken ct = default) => await _context.Stations
            .AnyAsync(s => s.Name.ToLower() == name.ToLower() && s.Id != excludedId, ct);

    public async Task<(IReadOnlyCollection<Station> Items, int TotalCount)> GetAllAsync(PaginationRequest pagination, StationStatus? status = null,
        string? search = null, CancellationToken ct = default)
    {
        var query = BuildFilteredQuery(status, search);
        var totalCount = await query.CountAsync(ct);
        var items = await query.Include(s => s.User).Include(s => s.Spaces).AsSplitQuery()
            .OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id).Skip(pagination.Skip).Take(pagination.PageSize).ToListAsync(ct);
        return (items, totalCount);
    }

    public async Task<IReadOnlyCollection<Station>> GetAllForExportAsync(StationStatus? status = null, string? search = null, CancellationToken ct = default)
    {
        return await BuildFilteredQuery(status, search).Include(s => s.User).Include(s => s.Spaces).AsSplitQuery()
            .OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id).ToListAsync(ct);
    }

    private IQueryable<Station> BuildFilteredQuery(StationStatus? status, string? search)
    {
        var query = _context.Stations.AsNoTracking();

        if (status.HasValue)
            query = query.Where(s => s.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(s => EF.Functions.Like(s.Name, pattern) || (s.User != null && EF.Functions.Like(s.User.FullName, pattern)));
        }

        return query;
    }

    public async Task<Station?> GetByIdWithSpacesAsync(long id, CancellationToken ct = default) => await _context.Stations
            .Include(s => s.User).Include(s => s.Spaces).FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task UpdateAsync(Station station)
    {
        _context.Stations.Update(station);
        await _context.SaveChangesAsync();
    }
}
