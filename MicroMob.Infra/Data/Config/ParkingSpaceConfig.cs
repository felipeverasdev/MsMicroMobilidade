using MicroMob.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MicroMob.Infra.Data.Config;

public class ParkingSpaceConfig : IEntityTypeConfiguration<ParkingSpace>
{
    public void Configure(EntityTypeBuilder<ParkingSpace> builder)
    {
        builder.ToTable("ParkingSpaces");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code)
            .IsRequired()
            .HasMaxLength(20);
        builder.HasIndex(x => x.Code)
            .IsUnique();
builder.Property(x => x.AllowedVehicleType)
            .IsRequired();
        builder.Property(x => x.HasChargingPoint)
            .IsRequired();

        builder.Property(x => x.IsOccupied)
            .IsRequired();
        builder.Property(x => x.CurrentVehicleType)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired();
        builder.Property(x => x.UpdatedAt)
            .IsRequired();
    }