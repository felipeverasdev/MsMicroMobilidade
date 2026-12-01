using MicroMob.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MicroMob.Infra.Data.Config;

public class SpaceConfig : IEntityTypeConfiguration<Space>
{
    public void Configure(EntityTypeBuilder<Space> builder)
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
    }
    }