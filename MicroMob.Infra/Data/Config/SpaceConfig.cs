using MicroMob.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MicroMob.Infra.Data.Config;

public class SpaceConfig : IEntityTypeConfiguration<Space>
{
    public void Configure(EntityTypeBuilder<Space> builder)
    {
        builder.ToTable("Spaces");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasFilter("\"IsActive\" = 1");

        builder.Property(x => x.SpaceType)
            .IsRequired();

        builder.Property(x => x.AllowedVehicleType)
            .IsRequired(false);

        builder.Property(x => x.HasChargingPoint)
            .IsRequired();

        builder.Property(x => x.IsOccupied)
            .IsRequired();

        builder.Property(x => x.ParkedVehicleId)
            .IsRequired(false);

        builder.HasIndex(x => x.ParkedVehicleId)
            .IsUnique()
            .HasFilter("\"ParkedVehicleId\" IS NOT NULL AND \"IsActive\" = 1");

        builder.HasOne(x => x.ParkedVehicle)
            .WithOne(v => v.CurrentSpace)
            .HasForeignKey<Space>(x => x.ParkedVehicleId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Property(x => x.StationId)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired();

        builder.HasQueryFilter(x => x.IsActive);
    }
}
