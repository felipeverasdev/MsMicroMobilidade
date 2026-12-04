using MicroMob.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MicroMob.Infra.Data.Config;

public class StationConfig : IEntityTypeConfiguration<Station>
{
    public void Configure(EntityTypeBuilder<Station> builder)
    {
        builder.ToTable("Stations");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.HasIndex(x => x.Name)
            .IsUnique()
            .HasFilter("\"IsActive\" = 1");

        builder.OwnsOne(x => x.Address, address =>
        {
            address.Property(a => a.Street)
                .HasColumnName("Street")
                .HasMaxLength(150)
                .IsRequired();

            address.Property(a => a.Number)
                .HasColumnName("Number")
                .HasMaxLength(20)
                .IsRequired();

            address.Property(a => a.Complement)
                .HasColumnName("Complement")
                .HasMaxLength(100)
                .IsRequired(false);

            address.Property(a => a.Neighborhood)
                .HasColumnName("Neighborhood")
                .HasMaxLength(100)
                .IsRequired();

            address.Property(a => a.City)
                .HasColumnName("City")
                .HasMaxLength(100)
                .IsRequired();

            address.Property(a => a.State)
                .HasColumnName("State")
                .HasMaxLength(2)
                .IsRequired();

            address.Property(a => a.ZipCode)
                .HasColumnName("ZipCode")
                .HasMaxLength(8)
                .IsRequired();
        });

        builder.Navigation(x => x.Address)
            .IsRequired();

        builder.Property(x => x.ReferencePoint)
            .IsRequired(false)
            .HasMaxLength(200);

        builder.Property(x => x.TotalCapacity)
            .IsRequired();

        builder.Property(x => x.Is24Hours)
            .IsRequired();

        builder.Property(x => x.OpeningTime)
            .IsRequired(false);

        builder.Property(x => x.ClosingTime)
            .IsRequired(false);

        builder.Property(x => x.Status)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired();

        builder.HasMany(x => x.Spaces)
            .WithOne(x => x.Station)
            .HasForeignKey(x => x.StationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.Spaces)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasQueryFilter(x => x.IsActive);
    }
}
