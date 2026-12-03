using Microsoft.EntityFrameworkCore.Storage;
using PharmaLIMS.Data;
using PharmaLIMS.Models;

namespace PharmaLIMS.Repositories;

/// <summary>
/// Coordinates a single transactional boundary across all repositories.
/// Services depend on this — never on ApplicationDbContext directly.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    // Security / administration
    IRepository<User> Users { get; }
    IRepository<Role> Roles { get; }
    IRepository<Permission> Permissions { get; }
    IRepository<RolePermission> RolePermissions { get; }

    // Master data
    IRepository<Product> Products { get; }
    IRepository<TestMaster> TestMasters { get; }
    IRepository<Specification> Specifications { get; }
    IRepository<SpecificationLimit> SpecificationLimits { get; }

    // Samples & testing
    ISampleRepository Samples { get; }
    IRepository<SampleStatusHistory> SampleStatusHistories { get; }
    IRepository<SampleTest> SampleTests { get; }
    ITestResultRepository TestResults { get; }
    IRepository<ResultVersion> ResultVersions { get; }

    // Workflow
    IRepository<ReviewRecord> ReviewRecords { get; }
    IRepository<ApprovalRecord> ApprovalRecords { get; }
    IRepository<ElectronicSignature> ElectronicSignatures { get; }
    IRepository<OosInvestigation> OosInvestigations { get; }

    // Audit
    IRepository<AuditTrail> AuditTrails { get; }

    /// <summary>Sets per-request audit context (user, reason, IP) for SaveChanges.</summary>
    void SetAuditContext(AuditContextInfo info);

    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns the EF execution strategy. Multi-step transactional operations
    /// must wrap BeginTransaction + work + SaveChanges inside
    /// strategy.ExecuteAsync(...) when retry-on-failure is enabled.
    /// </summary>
    IExecutionStrategy CreateExecutionStrategy();

    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default);
}
