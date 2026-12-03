using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmaLIMS.Models;

namespace PharmaLIMS.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.HasKey(u => u.Id);
        b.Property(u => u.Email).HasMaxLength(256).IsRequired();
        b.HasIndex(u => u.Email).IsUnique();
        b.Property(u => u.FullName).HasMaxLength(200).IsRequired();
        b.Property(u => u.PasswordHash).HasMaxLength(512).IsRequired();
        b.Property(u => u.IsActive).HasDefaultValue(true);
        b.Property(u => u.FailedLoginAttempts).HasDefaultValue(0);
        b.HasIndex(u => u.RoleId);
        b.HasOne(u => u.Role).WithMany(r => r.Users)
            .HasForeignKey(u => u.RoleId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.HasKey(r => r.Id);
        b.Property(r => r.Name).HasMaxLength(100).IsRequired();
        b.HasIndex(r => r.Name).IsUnique();
        b.Property(r => r.Description).HasMaxLength(500);
        b.Property(r => r.IsSystem).HasDefaultValue(false);
    }
}

public class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> b)
    {
        b.HasKey(p => p.Id);
        b.Property(p => p.Code).HasMaxLength(150).IsRequired();
        b.HasIndex(p => p.Code).IsUnique();
        b.Property(p => p.Name).HasMaxLength(200).IsRequired();
        b.Property(p => p.Description).HasMaxLength(500);
        b.Property(p => p.Module).HasMaxLength(100);
    }
}

public class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> b)
    {
        b.HasKey(rp => new { rp.RoleId, rp.PermissionId });
        b.HasOne(rp => rp.Role).WithMany(r => r.RolePermissions)
            .HasForeignKey(rp => rp.RoleId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(rp => rp.Permission).WithMany(p => p.RolePermissions)
            .HasForeignKey(rp => rp.PermissionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class SampleConfiguration : IEntityTypeConfiguration<Sample>
{
    public void Configure(EntityTypeBuilder<Sample> b)
    {
        b.HasKey(s => s.Id);
        b.Property(s => s.SampleNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(s => s.SampleNumber).IsUnique();
        b.Property(s => s.BatchNumber).HasMaxLength(100).IsRequired();
        b.Property(s => s.Supplier).HasMaxLength(300);
        b.Property(s => s.SampleType).HasConversion<string>().HasMaxLength(30);
        b.Property(s => s.Quantity).HasPrecision(18, 4);
        b.Property(s => s.Unit).HasMaxLength(30);
        b.Property(s => s.Priority).HasConversion<string>().HasMaxLength(20);
        b.Property(s => s.Status).HasConversion<string>().HasMaxLength(30);
        b.Property(s => s.StatusReason).HasMaxLength(1000);
        b.HasIndex(s => s.ProductId);
        b.HasIndex(s => s.ReceivedById);
        b.HasIndex(s => s.ReceivedDate);
        b.HasIndex(s => s.DueDate);
        b.HasIndex(s => new { s.Status, s.Priority });
        b.HasOne(s => s.Product).WithMany(p => p.Samples)
            .HasForeignKey(s => s.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(s => s.ReceivedBy).WithMany()
            .HasForeignKey(s => s.ReceivedById).OnDelete(DeleteBehavior.Restrict);
    }
}

public class SampleStatusHistoryConfiguration : IEntityTypeConfiguration<SampleStatusHistory>
{
    public void Configure(EntityTypeBuilder<SampleStatusHistory> b)
    {
        b.HasKey(h => h.Id);
        b.Property(h => h.FromStatus).HasConversion<string>().HasMaxLength(30);
        b.Property(h => h.ToStatus).HasConversion<string>().HasMaxLength(30);
        b.Property(h => h.Reason).HasMaxLength(1000);
        b.HasIndex(h => h.ChangedById);
        b.HasIndex(h => new { h.SampleId, h.ChangedAt });
        b.HasOne(h => h.Sample).WithMany(s => s.StatusHistory)
            .HasForeignKey(h => h.SampleId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(h => h.ChangedBy).WithMany()
            .HasForeignKey(h => h.ChangedById).OnDelete(DeleteBehavior.Restrict);
    }
}

public class SampleTestConfiguration : IEntityTypeConfiguration<SampleTest>
{
    public void Configure(EntityTypeBuilder<SampleTest> b)
    {
        b.HasKey(t => t.Id);
        b.Property(t => t.Status).HasConversion<string>().HasMaxLength(30);
        b.HasIndex(t => t.AnalystId);
        b.HasIndex(t => t.CurrentResultId);
        b.HasIndex(t => t.SpecificationLimitId);
        b.HasIndex(t => t.Status);
        b.HasIndex(t => t.TestMasterId);
        b.HasIndex(t => new { t.SampleId, t.TestMasterId }).IsUnique();
        b.HasOne(t => t.Sample).WithMany(s => s.Tests)
            .HasForeignKey(t => t.SampleId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(t => t.TestMaster).WithMany(tm => tm.SampleTests)
            .HasForeignKey(t => t.TestMasterId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(t => t.SpecificationLimit).WithMany()
            .HasForeignKey(t => t.SpecificationLimitId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(t => t.Analyst).WithMany()
            .HasForeignKey(t => t.AnalystId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(t => t.CurrentResult).WithMany()
            .HasForeignKey(t => t.CurrentResultId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class TestResultConfiguration : IEntityTypeConfiguration<TestResult>
{
    public void Configure(EntityTypeBuilder<TestResult> b)
    {
        b.HasKey(r => r.Id);
        b.Property(r => r.NumericValue).HasPrecision(18, 6);
        b.Property(r => r.TextValue).HasMaxLength(1000);
        b.Property(r => r.Outcome).HasConversion<string>().HasMaxLength(20);
        b.Property(r => r.Comments).HasMaxLength(1000);
        b.HasIndex(r => r.SampleTestId);
        b.HasIndex(r => r.Outcome);
        b.HasIndex(r => r.EnteredById);
        b.HasOne(r => r.SampleTest).WithMany(st => st.Results)
            .HasForeignKey(r => r.SampleTestId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(r => r.EnteredBy).WithMany()
            .HasForeignKey(r => r.EnteredById).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ResultVersionConfiguration : IEntityTypeConfiguration<ResultVersion>
{
    public void Configure(EntityTypeBuilder<ResultVersion> b)
    {
        b.HasKey(v => v.Id);
        b.Property(v => v.NumericValue).HasPrecision(18, 6);
        b.Property(v => v.TextValue).HasMaxLength(1000);
        b.Property(v => v.Outcome).HasConversion<string>().HasMaxLength(20);
        b.Property(v => v.Comments).HasMaxLength(1000);
        b.Property(v => v.Reason).HasMaxLength(1000);
        b.HasIndex(v => v.ChangedById);
        b.HasIndex(v => new { v.TestResultId, v.VersionNumber }).IsUnique();
        b.HasOne(v => v.TestResult).WithMany(r => r.Versions)
            .HasForeignKey(v => v.TestResultId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(v => v.ChangedBy).WithMany()
            .HasForeignKey(v => v.ChangedById).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ReviewRecordConfiguration : IEntityTypeConfiguration<ReviewRecord>
{
    public void Configure(EntityTypeBuilder<ReviewRecord> b)
    {
        b.HasKey(r => r.Id);
        b.Property(r => r.Action).HasConversion<string>().HasMaxLength(30);
        b.Property(r => r.Comment).HasMaxLength(1000);
        b.HasIndex(r => r.ReviewerId);
        b.HasIndex(r => r.SampleTestId);
        b.HasIndex(r => r.SignatureId);
        b.HasOne(r => r.SampleTest).WithMany(st => st.Reviews)
            .HasForeignKey(r => r.SampleTestId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(r => r.Reviewer).WithMany()
            .HasForeignKey(r => r.ReviewerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(r => r.Signature).WithMany()
            .HasForeignKey(r => r.SignatureId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ApprovalRecordConfiguration : IEntityTypeConfiguration<ApprovalRecord>
{
    public void Configure(EntityTypeBuilder<ApprovalRecord> b)
    {
        b.HasKey(a => a.Id);
        b.Property(a => a.Decision).HasConversion<string>().HasMaxLength(20);
        b.Property(a => a.Comment).HasMaxLength(1000);
        b.HasIndex(a => a.ApproverId);
        b.HasIndex(a => a.SampleId);
        b.HasIndex(a => a.SignatureId);
        b.HasOne(a => a.Sample).WithMany(s => s.Approvals)
            .HasForeignKey(a => a.SampleId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(a => a.Approver).WithMany()
            .HasForeignKey(a => a.ApproverId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(a => a.Signature).WithMany()
            .HasForeignKey(a => a.SignatureId).OnDelete(DeleteBehavior.Restrict);
    }
}
