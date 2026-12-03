using Microsoft.EntityFrameworkCore.Storage;
using PharmaLIMS.Data;
using PharmaLIMS.Models;

namespace PharmaLIMS.Repositories;

/// <inheritdoc />
public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private bool _disposed;

    public UnitOfWork(ApplicationDbContext context) => _context = context;

    private IRepository<User>? _users;
    public IRepository<User> Users => _users ??= new Repository<User>(_context);

    private IRepository<Role>? _roles;
    public IRepository<Role> Roles => _roles ??= new Repository<Role>(_context);

    private IRepository<Permission>? _permissions;
    public IRepository<Permission> Permissions => _permissions ??= new Repository<Permission>(_context);

    private IRepository<RolePermission>? _rolePermissions;
    public IRepository<RolePermission> RolePermissions => _rolePermissions ??= new Repository<RolePermission>(_context);

    private IRepository<Product>? _products;
    public IRepository<Product> Products => _products ??= new Repository<Product>(_context);

    private IRepository<TestMaster>? _testMasters;
    public IRepository<TestMaster> TestMasters => _testMasters ??= new Repository<TestMaster>(_context);

    private IRepository<Specification>? _specifications;
    public IRepository<Specification> Specifications => _specifications ??= new Repository<Specification>(_context);

    private IRepository<SpecificationLimit>? _specificationLimits;
    public IRepository<SpecificationLimit> SpecificationLimits => _specificationLimits ??= new Repository<SpecificationLimit>(_context);

    private ISampleRepository? _samples;
    public ISampleRepository Samples => _samples ??= new SampleRepository(_context);

    private IRepository<SampleStatusHistory>? _sampleStatusHistories;
    public IRepository<SampleStatusHistory> SampleStatusHistories => _sampleStatusHistories ??= new Repository<SampleStatusHistory>(_context);

    private IRepository<SampleTest>? _sampleTests;
    public IRepository<SampleTest> SampleTests => _sampleTests ??= new Repository<SampleTest>(_context);

    private ITestResultRepository? _testResults;
    public ITestResultRepository TestResults => _testResults ??= new TestResultRepository(_context);

    private IRepository<ResultVersion>? _resultVersions;
    public IRepository<ResultVersion> ResultVersions => _resultVersions ??= new Repository<ResultVersion>(_context);

    private IRepository<ReviewRecord>? _reviewRecords;
    public IRepository<ReviewRecord> ReviewRecords => _reviewRecords ??= new Repository<ReviewRecord>(_context);

    private IRepository<ApprovalRecord>? _approvalRecords;
    public IRepository<ApprovalRecord> ApprovalRecords => _approvalRecords ??= new Repository<ApprovalRecord>(_context);

    private IRepository<ElectronicSignature>? _electronicSignatures;
    public IRepository<ElectronicSignature> ElectronicSignatures => _electronicSignatures ??= new Repository<ElectronicSignature>(_context);

    private IRepository<OosInvestigation>? _oosInvestigations;
    public IRepository<OosInvestigation> OosInvestigations => _oosInvestigations ??= new Repository<OosInvestigation>(_context);

    private IRepository<AuditTrail>? _auditTrails;
    public IRepository<AuditTrail> AuditTrails => _auditTrails ??= new Repository<AuditTrail>(_context);

    public void SetAuditContext(AuditContextInfo info) => _context.AuditInfo = info;

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => _context.SaveChangesAsync(ct);

    public IExecutionStrategy CreateExecutionStrategy()
        => _context.Database.CreateExecutionStrategy();

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default)
        => _context.Database.BeginTransactionAsync(ct);

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            _context.Dispose();
        }
        _disposed = true;
    }
}
