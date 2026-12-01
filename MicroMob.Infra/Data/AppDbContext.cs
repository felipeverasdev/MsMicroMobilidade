using System.Reflection;
using MicroMob.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MicroMob.Infra.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<ParkingSpace> ParkingSpaces => Set<ParkingSpace>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }
}
