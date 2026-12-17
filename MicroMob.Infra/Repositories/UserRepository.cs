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

    public async Task<bool> ExistsByEmailAsync(Email email)
        => await _context.Users
            .AnyAsync(u => u.Email == email);

    public async Task<bool> ExistsByEmailExcludingIdAsync(Email email, long excludedId)
        => await _context.Users
            .AnyAsync(u => u.Email == email && u.Id != excludedId);

    public async Task<bool> ExistsByCpfAsync(Cpf cpf)
        => await _context.Users
            .AnyAsync(u => u.Cpf == cpf);

    public async Task<(IReadOnlyCollection<User> Items, int TotalCount)> GetAllAsync(PaginationRequest pagination, UserRole? role = null, UserStatus? status = null)
    {
        var query = _context.Users.AsNoTracking();

        if (role.HasValue)
            query = query.Where(u => u.Role == role.Value);

        if (status.HasValue)
            query = query.Where(u => u.Status == status.Value);

        var totalCount = await query.CountAsync();

        var items = await query.OrderBy(o => o.FullName).ThenBy(o => o.Id).Skip(pagination.Skip).Take(pagination.PageSize).ToListAsync();

        return (items, totalCount);
    }

    public async Task<User?> GetByIdAsync(long id)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<User?> GetByEmailAsync(Email email)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<User?> GetByIdWithStationsAsync(long id)
        => await _context.Users
            .Include(u => u.Stations)
            .FirstOrDefaultAsync(u => u.Id == id);

    public async Task UpdateAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }
}
