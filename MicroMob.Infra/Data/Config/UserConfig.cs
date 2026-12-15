using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MicroMob.Infra.Data.Config;

public class UserConfig : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FullName)
            .IsRequired()
            .HasMaxLength(User.MaxFullNameLength);

        builder.Property(x => x.Email)
            .HasConversion(
                email => email.Value,
                value => Email.Create(value))
            .IsRequired()
            .HasMaxLength(Email.MaxLength);

        builder.HasIndex(x => x.Email)
            .IsUnique()
            .HasFilter("\"IsActive\" = 1");

        builder.Property(x => x.Cpf)
            .HasConversion(
                cpf => cpf.Value,
                value => Cpf.Create(value))
            .IsRequired()
            .HasMaxLength(Cpf.Length);

        builder.HasIndex(x => x.Cpf)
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

        builder.Property(x => x.Role)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired();

        builder.Property(x => x.PasswordHash)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired();

        builder.HasMany(x => x.Stations)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.Stations)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasQueryFilter(x => x.IsActive);
    }
}
