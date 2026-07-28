using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("Branches");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(b => b.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(b => b.Code)
            .IsUnique();

        builder.Property(b => b.Address)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(b => b.Phone)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(b => b.Email)
            .IsRequired()
            .HasMaxLength(255);

        builder.HasIndex(b => b.Email)
            .IsUnique();

        builder.Property(b => b.Description)
            .HasMaxLength(1000);

        builder.Property(b => b.Latitude)
            .HasMaxLength(50);

        builder.Property(b => b.Longitude)
            .HasMaxLength(50);

        builder.Property(b => b.OpeningTime)
            .IsRequired();

        builder.Property(b => b.ClosingTime)
            .IsRequired();

        // Relationships
        builder.HasMany(b => b.Books)
            .WithOne()
            .HasForeignKey("BranchId")
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(b => b.Members)
            .WithOne()
            .HasForeignKey("BranchId")
            .OnDelete(DeleteBehavior.SetNull);
    }
}