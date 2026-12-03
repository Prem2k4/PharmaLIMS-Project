using PharmaLIMS.Models;

namespace PharmaLIMS.Services;

public class AnalystWorkloadItem
{
    public int AnalystId { get; set; }
    public string AnalystName { get; set; } = string.Empty;
    public int PendingCount { get; set; }
    public int AssignedCount { get; set; }
    public int InProgressCount { get; set; }
    public int CompletedCount { get; set; }
    public int TotalOpen => PendingCount + AssignedCount + InProgressCount;
}

/// <summary>Allotment of sample tests to analysts.</summary>
public interface IAllotmentService
{
    /// <summary>Active users holding the Analyst role.</summary>
    Task<IReadOnlyList<User>> GetAnalystsAsync();

    /// <summary>Per-analyst open/completed workload.</summary>
    Task<IReadOnlyList<AnalystWorkloadItem>> GetWorkloadAsync();

    /// <summary>Tests awaiting allotment or reassignment.</summary>
    Task<IReadOnlyList<SampleTest>> GetPendingTestsAsync(int? analystId = null);

    /// <summary>Assigns (or reassigns) a test to an analyst.</summary>
    Task AssignAsync(int sampleTestId, int analystId, User user, string? ip = null);
}
