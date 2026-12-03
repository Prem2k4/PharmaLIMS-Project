using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using PharmaLIMS.Models;

namespace PharmaLIMS.Data;

/// <summary>
/// Ambient audit context populated by services/controllers per request so the
/// SaveChanges pipeline can stamp audit fields and write AuditTrail rows
/// (21 CFR Part 11 / ALCOA+).
/// </summary>
public sealed class AuditContextInfo
{
    public int? UserId { get; set; }
    public string? UserName { get; set; }
    public string? Reason { get; set; }
    public string? IpAddress { get; set; }
}

/// <summary>
/// EF Core context for the LIMS. Applies:
///  - soft-delete global query filters for all EntityBase types
///  - automatic CreatedAt/CreatedBy/UpdatedAt/UpdatedBy stamping
///  - append-only AuditTrail capture on every SaveChanges
///  - physical deletes converted to soft deletes for GxP records
/// </summary>
public class ApplicationDbContext : DbContext
{
    /// <summary>Per-request audit information set by services before saving.</summary>
    public AuditContextInfo? AuditInfo { get; set; }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<TestMaster> TestMasters => Set<TestMaster>();
    public DbSet<Specification> Specifications => Set<Specification>();
    public DbSet<SpecificationLimit> SpecificationLimits => Set<SpecificationLimit>();
    public DbSet<Sample> Samples => Set<Sample>();
    public DbSet<SampleStatusHistory> SampleStatusHistories => Set<SampleStatusHistory>();
    public DbSet<SampleTest> SampleTests => Set<SampleTest>();
    public DbSet<TestResult> TestResults => Set<TestResult>();
    public DbSet<ResultVersion> ResultVersions => Set<ResultVersion>();
    public DbSet<ReviewRecord> ReviewRecords => Set<ReviewRecord>();
    public DbSet<ApprovalRecord> ApprovalRecords => Set<ApprovalRecord>();
    public DbSet<ElectronicSignature> ElectronicSignatures => Set<ElectronicSignature>();
    public DbSet<OosInvestigation> OosInvestigations => Set<OosInvestigation>();
    public DbSet<AuditTrail> AuditTrails => Set<AuditTrail>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        ApplySoftDeleteFilters(modelBuilder);
    }

    private static void ApplySoftDeleteFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(EntityBase).IsAssignableFrom(entityType.ClrType))
                continue;

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var property = Expression.Property(parameter, nameof(EntityBase.IsDeleted));
            var filter = Expression.Lambda(Expression.Not(property), parameter);
            entityType.SetQueryFilter(filter);
        }
    }

    public override int SaveChanges()
        => SaveChangesAsync(CancellationToken.None).GetAwaiter().GetResult();

    /// <summary>
    /// Saves changes while:
    ///  1. stamping audit fields on EntityBase instances,
    ///  2. converting hard deletes into soft deletes,
    ///  3. writing an append-only AuditTrail row per changed entity.
    /// Audit rows are saved inside the same transaction when one is not
    /// already supplied by the caller.
    /// </summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // With EnableRetryOnFailure, transactions must run inside the
        // execution strategy so the whole unit is retriable.
        var strategy = Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(async ct => await SaveChangesCoreAsync(ct), cancellationToken);
    }

    private async Task<int> SaveChangesCoreAsync(CancellationToken cancellationToken)
    {
        StampAuditFields();
        ConvertDeletesToSoftDeletes();

        var pendingAudits = CaptureAuditEntries();

        var ownsTransaction = Database.CurrentTransaction == null;
        if (ownsTransaction)
            await Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var result = await base.SaveChangesAsync(cancellationToken);

            if (pendingAudits.Count > 0)
            {
                foreach (var pending in pendingAudits)
                {
                    pending.RecordId = pending.Entry.Entity is EntityBase entity ? entity.Id : null;
                    AuditTrails.Add(pending.ToAuditTrail());
                }
                await base.SaveChangesAsync(cancellationToken);
            }

            if (ownsTransaction && Database.CurrentTransaction != null)
                await Database.CurrentTransaction.CommitAsync(cancellationToken);

            return result;
        }
        catch
        {
            if (ownsTransaction && Database.CurrentTransaction != null)
                await Database.CurrentTransaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private void StampAuditFields()
    {
        var now = DateTime.UtcNow;
        var user = AuditInfo?.UserName;

        foreach (var entry in ChangeTracker.Entries<EntityBase>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    entry.Entity.CreatedBy = user;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.UpdatedBy = user;
                    break;
            }
        }
    }

    private void ConvertDeletesToSoftDeletes()
    {
        foreach (var entry in ChangeTracker.Entries<EntityBase>()
                     .Where(e => e.State == EntityState.Deleted)
                     .ToList())
        {
            entry.State = EntityState.Modified;
            entry.Entity.IsDeleted = true;
            entry.Entity.UpdatedAt = DateTime.UtcNow;
            entry.Entity.UpdatedBy = AuditInfo?.UserName;
        }
    }

    private List<PendingAudit> CaptureAuditEntries()
    {
        var audits = new List<PendingAudit>();
        var info = AuditInfo;

        foreach (var entry in ChangeTracker.Entries()
                     .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                     .ToList())
        {
            // AuditTrail rows are written by this pipeline — never audit themselves.
            if (entry.Entity is AuditTrail)
                continue;

            var action = entry.State switch
            {
                EntityState.Added => "Create",
                EntityState.Modified => "Update",
                EntityState.Deleted => "Delete",
                _ => "Unknown"
            };

            audits.Add(new PendingAudit
            {
                Entry = entry,
                Action = action,
                UserId = info?.UserId,
                UserName = info?.UserName,
                Reason = info?.Reason,
                IpAddress = info?.IpAddress,
                OldValue = entry.State == EntityState.Added ? null : SerializeChanged(entry, original: true),
                NewValue = entry.State == EntityState.Deleted ? null : SerializeChanged(entry, original: false)
            });
        }

        return audits;
    }

    private static string? SerializeChanged(EntityEntry entry, bool original)
    {
        var values = new Dictionary<string, object?>();
        foreach (var property in entry.Properties)
        {
            if (!property.IsModified && entry.State != EntityState.Added && !original)
                continue;

            var value = original ? property.OriginalValue : property.CurrentValue;

            if (value is IQueryable ||
                value?.GetType().Namespace?.StartsWith("Microsoft.EntityFrameworkCore") == true)
                continue;

            values[property.Metadata.Name] = value;
        }

        return values.Count == 0 ? null : JsonSerializer.Serialize(values);
    }

    private sealed class PendingAudit
    {
        public required EntityEntry Entry { get; init; }
        public required string Action { get; init; }
        public int? UserId { get; init; }
        public string? UserName { get; init; }
        public string? Reason { get; init; }
        public string? IpAddress { get; init; }
        public string? OldValue { get; init; }
        public string? NewValue { get; init; }
        public int? RecordId { get; set; }

        public AuditTrail ToAuditTrail() => new()
        {
            Timestamp = DateTime.UtcNow,
            UserId = UserId,
            UserName = UserName,
            Action = Action,
            EntityName = Entry.Entity.GetType().Name,
            RecordId = RecordId,
            OldValue = OldValue,
            NewValue = NewValue,
            Reason = Reason,
            IpAddress = IpAddress
        };
    }
}
