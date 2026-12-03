namespace PharmaLIMS.Models;

/// <summary>
/// One test assigned to a sample, generated from the product's active
/// specification at assignment time. Tracks the assigned analyst and the
/// current result.
/// </summary>
public class SampleTest : EntityBase
{
    public int SampleId { get; set; }
    public Sample Sample { get; set; } = null!;

    public int TestMasterId { get; set; }
    public TestMaster TestMaster { get; set; } = null!;

    /// <summary>The specification limit this test is judged against.</summary>
    public int? SpecificationLimitId { get; set; }
    public SpecificationLimit? SpecificationLimit { get; set; }

    /// <summary>Analyst assigned to execute the test (null until allotted).</summary>
    public int? AnalystId { get; set; }
    public User? Analyst { get; set; }

    public SampleTestStatus Status { get; set; } = SampleTestStatus.Pending;
    public DateTime? AssignedAt { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? CompletedAt { get; set; }

    /// <summary>The current (latest) result for this test.</summary>
    public int? CurrentResultId { get; set; }
    public TestResult? CurrentResult { get; set; }

    public ICollection<TestResult> Results { get; set; } = new List<TestResult>();
    public ICollection<ReviewRecord> Reviews { get; set; } = new List<ReviewRecord>();
}
