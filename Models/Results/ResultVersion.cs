namespace PharmaLIMS.Models;

/// <summary>
/// Immutable snapshot of a test result at a point in time. Corrections create a
/// new version with a mandatory reason — previous values remain traceable.
/// </summary>
public class ResultVersion
{
    public int Id { get; set; }

    public int TestResultId { get; set; }
    public TestResult TestResult { get; set; } = null!;

    public int VersionNumber { get; set; }

    public decimal? NumericValue { get; set; }

    public string? TextValue { get; set; }

    public bool? PassFailValue { get; set; }

    public ResultOutcome Outcome { get; set; }

    public string? Comments { get; set; }

    /// <summary>Mandatory reason for the correction.</summary>
    public string? Reason { get; set; }

    public int ChangedById { get; set; }
    public User ChangedBy { get; set; } = null!;

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
