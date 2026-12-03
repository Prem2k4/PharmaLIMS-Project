namespace PharmaLIMS.Models;

/// <summary>
/// Current result for a sample test. Results are never overwritten:
/// corrections create a new TestResult/ResultVersion pair with a mandatory
/// reason.
/// </summary>
public class TestResult : EntityBase
{
    public int SampleTestId { get; set; }
    public SampleTest SampleTest { get; set; } = null!;

    /// <summary>Numeric result for Numeric tests.</summary>
    public decimal? NumericValue { get; set; }

    /// <summary>Text result for Text tests.</summary>
    public string? TextValue { get; set; }

    /// <summary>Pass/Fail result for PassFail tests.</summary>
    public bool? PassFailValue { get; set; }

    /// <summary>Outcome auto-computed against the specification limit.</summary>
    public ResultOutcome Outcome { get; set; } = ResultOutcome.Pending;

    public int EnteredById { get; set; }
    public User EnteredBy { get; set; } = null!;
    public DateTime EnteredAt { get; set; } = DateTime.UtcNow;

    public string? Comments { get; set; }

    public ICollection<ResultVersion> Versions { get; set; } = new List<ResultVersion>();
}
