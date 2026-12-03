using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PharmaLIMS.Models;

namespace PharmaLIMS.Data.Configurations;

public class ElectronicSignatureConfiguration : IEntityTypeConfiguration<ElectronicSignature>
{
    public void Configure(EntityTypeBuilder<ElectronicSignature> b)
    {
        b.HasKey(s => s.Id);
        b.Property(s => s.Meaning).HasMaxLength(200).IsRequired();
        b.Property(s => s.EntityType).HasMaxLength(100).IsRequired();
        b.HasIndex(s => new { s.EntityType, s.EntityId });
        b.Property(s => s.IpAddress).HasMaxLength(50);

        b.HasOne(s => s.User)
            .WithMany(u => u.Signatures)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class OosInvestigationConfiguration : IEntityTypeConfiguration<OosInvestigation>
{
    public void Configure(EntityTypeBuilder<OosInvestigation> b)
    {
        b.HasKey(o => o.Id);
        b.Property(o => o.Status).HasConversion<string>().HasMaxLength(40);
        b.Property(o => o.QualityDecision).HasConversion<string>().HasMaxLength(30);
        b.Property(o => o.PhaseIFindings).HasMaxLength(2000);
        b.Property(o => o.SupervisorFindings).HasMaxLength(2000);
        b.Property(o => o.Conclusion).HasMaxLength(2000);
        b.Property(o => o.QualityDecisionReason).HasMaxLength(1000);

        b.HasOne(o => o.Sample)
            .WithMany(s => s.OosInvestigations)
            .HasForeignKey(o => o.SampleId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(o => o.TestResult)
            .WithMany()
            .HasForeignKey(o => o.TestResultId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(o => o.SampleTest)
            .WithMany()
            .HasForeignKey(o => o.SampleTestId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(o => o.RegisteredBy).WithMany().HasForeignKey(o => o.RegisteredById).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(o => o.PhaseICompletedBy).WithMany().HasForeignKey(o => o.PhaseICompletedById).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(o => o.SupervisorReviewedBy).WithMany().HasForeignKey(o => o.SupervisorReviewedById).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(o => o.ConcludedBy).WithMany().HasForeignKey(o => o.ConcludedById).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(o => o.QaApprovedBy).WithMany().HasForeignKey(o => o.QaApprovedById).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(o => o.QaSignature).WithMany().HasForeignKey(o => o.QaSignatureId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(o => new { o.SampleId, o.Status });
    }
}

public class AuditTrailConfiguration : IEntityTypeConfiguration<AuditTrail>
{
    public void Configure(EntityTypeBuilder<AuditTrail> b)
    {
        b.HasKey(a => a.Id);
        b.Property(a => a.Action).HasMaxLength(50).IsRequired();
        b.Property(a => a.EntityName).HasMaxLength(150).IsRequired();
        b.Property(a => a.UserName).HasMaxLength(200);
        b.Property(a => a.IpAddress).HasMaxLength(50);
        b.Property(a => a.Reason).HasMaxLength(1000);
        b.Property(a => a.OldValue).HasColumnType("nvarchar(max)");
        b.Property(a => a.NewValue).HasColumnType("nvarchar(max)");
        b.HasIndex(a => new { a.EntityName, a.RecordId });
        b.HasIndex(a => a.Timestamp);
        b.HasIndex(a => a.UserId);
    }
}
