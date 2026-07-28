using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Data.Configurations;

public class BranchInventoryConfiguration : IEntityTypeConfiguration<BranchInventory>
{
    public void Configure(EntityTypeBuilder<BranchInventory> builder)
    {
        builder.ToTable("BranchInventory");

        builder.HasKey(bi => bi.Id);

        builder.Property(bi => bi.TotalCopies)
            .IsRequired();

        builder.Property(bi => bi.AvailableCopies)
            .IsRequired();

        builder.Property(bi => bi.ReservedCopies)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(bi => bi.LocationInBranch)
            .HasMaxLength(100);

        builder.HasOne(bi => bi.Branch)
            .WithMany(b => b.Inventory)
            .HasForeignKey(bi => bi.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(bi => bi.Book)
            .WithMany(b => b.BranchInventory)
            .HasForeignKey(bi => bi.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique constraint - one inventory record per branch per book
        builder.HasIndex(bi => new { bi.BranchId, bi.BookId })
            .IsUnique();
    }
}