using MicroMob.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MicroMob.Infra.Data.Config;

public class VehicleConfig : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ToTable("Vehicles");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Category)
            .IsRequired();

        builder.Property(x => x.Model)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.SerialCode)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(x => x.SerialCode)
            .IsUnique()
            .HasFilter("\"IsActive\" = 1");

        builder.Property(x => x.BatteryLevel)
            .IsRequired(false);

        builder.Property(x => x.IsElectric)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired();

        builder.Property(x => x.CurrentUserId)
            .IsRequired(false);

        builder.HasIndex(x => x.CurrentUserId)
            .IsUnique()
            .HasFilter("\"CurrentUserId\" IS NOT NULL AND \"IsActive\" = 1");

        builder.HasOne(x => x.CurrentUser)
            .WithMany()
            .HasForeignKey(x => x.CurrentUserId)
            .OnDelete(DeleteBehavior.Restrict);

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
