using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Data;
using PharmaLIMS.Models;

namespace PharmaLIMS.Repositories;

/// <inheritdoc />
public class TestResultRepository : Repository<TestResult>, ITestResultRepository
{
    public TestResultRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IReadOnlyList<TestResult>> GetBySampleTestAsync(int sampleTestId, CancellationToken ct = default)
        => await Context.TestResults
            .Include(r => r.EnteredBy)
            .Where(r => r.SampleTestId == sampleTestId)
            .OrderByDescending(r => r.EnteredAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ResultVersion>> GetVersionsAsync(int testResultId, CancellationToken ct = default)
        => await Context.ResultVersions
            .Include(v => v.ChangedBy)
            .Where(v => v.TestResultId == testResultId)
            .OrderByDescending(v => v.VersionNumber)
            .ToListAsync(ct);

    public async Task<TestResult?> GetCurrentForSampleTestAsync(int sampleTestId, CancellationToken ct = default)
        => await Context.SampleTests
            .Where(t => t.Id == sampleTestId)
            .Select(t => t.CurrentResult)
            .FirstOrDefaultAsync(ct);
}
