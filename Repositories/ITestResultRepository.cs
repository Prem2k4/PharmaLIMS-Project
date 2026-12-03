using PharmaLIMS.Models;

namespace PharmaLIMS.Repositories;

/// <summary>Result-specific data access beyond the generic repository.</summary>
public interface ITestResultRepository : IRepository<TestResult>
{
    /// <summary>All results ever entered for a sample test.</summary>
    Task<IReadOnlyList<TestResult>> GetBySampleTestAsync(int sampleTestId, CancellationToken ct = default);

    /// <summary>All version snapshots for a result, newest first.</summary>
    Task<IReadOnlyList<ResultVersion>> GetVersionsAsync(int testResultId, CancellationToken ct = default);

    /// <summary>The result currently flagged on the sample test.</summary>
    Task<TestResult?> GetCurrentForSampleTestAsync(int sampleTestId, CancellationToken ct = default);
}
