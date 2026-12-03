using System.ComponentModel.DataAnnotations;
using PharmaLIMS.Models;

namespace PharmaLIMS.ViewModels;

public class ReviewQueueViewModel
{
    public IReadOnlyList<SampleTest> Items { get; set; } = Array.Empty<SampleTest>();
}

public class ReviewViewModel
{
    public int SampleTestId { get; set; }
    public string SampleNumber { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string TestName { get; set; } = string.Empty;
    public string AnalystName { get; set; } = string.Empty;
    public string ResultSummary { get; set; } = string.Empty;
    public string Specification { get; set; } = string.Empty;
    public ResultOutcome? Outcome { get; set; }
    public List<ReviewRecord> PreviousReviews { get; set; } = new();

    [Required, Display(Name = "Decision")]
    public ReviewAction Action { get; set; } = ReviewAction.Approve;

    [StringLength(1000)]
    public string? Comment { get; set; }

    [Required, DataType(DataType.Password), Display(Name = "Re-enter password to sign")]
    public string Password { get; set; } = string.Empty;
}

public class ApprovalQueueViewModel
{
    public IReadOnlyList<Sample> Items { get; set; } = Array.Empty<Sample>();
}

public class ApprovalViewModel
{
    public int SampleId { get; set; }
    public Sample? Sample { get; set; }

    [Required, Display(Name = "Decision")]
    public ApprovalDecision Decision { get; set; } = ApprovalDecision.Approved;

    [StringLength(1000)]
    public string? Comment { get; set; }

    [Required, DataType(DataType.Password), Display(Name = "Re-enter password to sign")]
    public string Password { get; set; } = string.Empty;
}
