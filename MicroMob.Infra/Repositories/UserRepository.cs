using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Infra.Data;
using Microsoft.EntityFrameworkCore;

namespace MicroMob.Infra.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(User user)
    {
        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsByEmailAsync(Email email, CancellationToken ct = default) => await _context.Users
            .AnyAsync(u => u.Email == email, ct);

    public async Task<bool> ExistsByEmailExcludingIdAsync(Email email, long excludedId, CancellationToken ct = default) => await _context.Users
            .AnyAsync(u => u.Email == email && u.Id != excludedId, ct);

    public async Task<bool> ExistsByCpfAsync(Cpf cpf, CancellationToken ct = default) => await _context.Users.AnyAsync(u => u.Cpf == cpf, ct);

    public async Task<(IReadOnlyCollection<User> Items, int TotalCount)> GetAllAsync(PaginationRequest pagination, UserRole? role = null,
        UserStatus? status = null, string? search = null, CancellationToken ct = default)
    {
        var query = BuildFilteredQuery(role, status, search);
        var totalCount = await query.CountAsync(ct);
        var items = await query.OrderBy(o => o.FullName).ThenBy(o => o.Id).Skip(pagination.Skip).Take(pagination.PageSize).ToListAsync(ct);
        return (items, totalCount);
    }

    public async Task<IReadOnlyCollection<User>> GetAllForExportAsync(UserRole? role = null, UserStatus? status = null, string? search = null, CancellationToken ct = default)
    {
        return await BuildFilteredQuery(role, status, search).OrderBy(u => u.FullName).ThenBy(u => u.Id).ToListAsync(ct);
    }

    private IQueryable<User> BuildFilteredQuery(UserRole? role, UserStatus? status, string? search)
    {
        var query = _context.Users.AsNoTracking();

        if (role.HasValue)
            query = query.Where(u => u.Role == role.Value);

        if (status.HasValue)
            query = query.Where(u => u.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(u => EF.Functions.Like(u.FullName, pattern) || EF.Functions.Like((string)(object)u.Email, pattern));
        }

        return query;
    }

    public async Task<User?> GetByIdAsync(long id, CancellationToken ct = default) => await _context.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task<User?> GetByEmailAsync(Email email, CancellationToken ct = default) => await _context.Users
            .FirstOrDefaultAsync(u => u.Email == email, ct);

    public async Task<User?> GetByIdWithStationsAsync(long id, CancellationToken ct = default) => await _context.Users
            .Include(u => u.Stations).FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task UpdateAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }
}
