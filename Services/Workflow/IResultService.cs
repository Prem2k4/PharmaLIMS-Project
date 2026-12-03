using PharmaLIMS.Models;

namespace PharmaLIMS.Services;

/// <summary>Values submitted for a single test result.</summary>
public class ResultInput
{
    public decimal? NumericValue { get; set; }
    public string? TextValue { get; set; }
    public bool? PassFailValue { get; set; }
    public string? Comments { get; set; }
}

/// <summary>
/// Result entry and versioned correction. Results are compared automatically
/// to the specification limit; OOS results spawn an OosInvestigation.
/// </summary>
public interface IResultService
{
    /// <summary>Tests allotted to the given analyst awaiting entry.</summary>
    Task<IReadOnlyList<SampleTest>> GetQueueAsync(int analystId);

    Task<SampleTest> GetForEntryAsync(int sampleTestId);
    Task<TestResult> GetResultAsync(int testResultId);
    Task<IReadOnlyList<ResultVersion>> GetVersionsAsync(int testResultId);

    /// <summary>Enters a new result (creates TestResult + ResultVersion v1).</summary>
    Task<TestResult> EnterResultAsync(int sampleTestId, ResultInput input, User user, string? ip = null);

    /// <summary>
    /// Corrects an existing result. The reason is mandatory; the previous
    /// value is preserved as a new ResultVersion — nothing is overwritten.
    /// </summary>
    Task CorrectResultAsync(int testResultId, ResultInput input, string reason, User user, string? ip = null);
}
