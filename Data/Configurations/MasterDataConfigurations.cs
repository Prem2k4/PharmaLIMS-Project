using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmaLIMS.Models;

namespace PharmaLIMS.Data.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.HasKey(p => p.Id);
        b.Property(p => p.Code).HasMaxLength(50).IsRequired();
        b.HasIndex(p => p.Code).IsUnique();
        b.Property(p => p.Name).HasMaxLength(300).IsRequired();
        b.Property(p => p.Grade).HasMaxLength(50);
        b.Property(p => p.Supplier).HasMaxLength(300);
        b.Property(p => p.StorageCondition).HasMaxLength(500);
        b.Property(p => p.IsActive).HasDefaultValue(true);
        b.Property(p => p.ProductType).HasConversion<string>().HasMaxLength(40);
    }
}

public class TestMasterConfiguration : IEntityTypeConfiguration<TestMaster>
{
    public void Configure(EntityTypeBuilder<TestMaster> b)
    {
        b.HasKey(t => t.Id);
        b.Property(t => t.Code).HasMaxLength(50).IsRequired();
        b.HasIndex(t => t.Code).IsUnique();
        b.Property(t => t.Name).HasMaxLength(300).IsRequired();
        b.Property(t => t.StpReference).HasMaxLength(100);
        b.Property(t => t.Unit).HasMaxLength(50);
        b.Property(t => t.DataType).HasConversion<string>().HasMaxLength(20);
        b.Property(t => t.IsActive).HasDefaultValue(true);
    }
}

public class SpecificationConfiguration : IEntityTypeConfiguration<Specification>
{
    public void Configure(EntityTypeBuilder<Specification> b)
    {
        b.HasKey(s => s.Id);
        b.Property(s => s.Version).HasDefaultValue(1);
        b.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(s => s.ChangeReason).HasMaxLength(1000);

        b.HasOne(s => s.Product)
            .WithMany(p => p.Specifications)
            .HasForeignKey(s => s.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // One Active specification version per product.
        b.HasIndex(s => new { s.ProductId, s.Status })
            .HasFilter("[Status] = 'Active' AND [IsDeleted] = 0")
            .IsUnique();

        b.HasIndex(s => new { s.ProductId, s.Version }).IsUnique();
    }
}

public class SpecificationLimitConfiguration : IEntityTypeConfiguration<SpecificationLimit>
{
    public void Configure(EntityTypeBuilder<SpecificationLimit> b)
    {
        b.HasKey(l => l.Id);
        b.Property(l => l.MinValue).HasPrecision(18, 6);
        b.Property(l => l.MaxValue).HasPrecision(18, 6);
        b.Property(l => l.AcceptanceText).HasMaxLength(500);
        b.Property(l => l.Unit).HasMaxLength(50);

        b.HasOne(l => l.Specification)
            .WithMany(s => s.Limits)
            .HasForeignKey(l => l.SpecificationId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(l => l.TestMaster)
            .WithMany(t => t.SpecificationLimits)
            .HasForeignKey(l => l.TestMasterId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(l => new { l.SpecificationId, l.TestMasterId }).IsUnique();
    }
}
