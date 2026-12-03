using System.ComponentModel.DataAnnotations;
using PharmaLIMS.Models;
using PharmaLIMS.Services;

namespace PharmaLIMS.ViewModels;

public class ResultEntryViewModel
{
    public int SampleTestId { get; set; }
    public string SampleNumber { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string BatchNumber { get; set; } = string.Empty;
    public string TestName { get; set; } = string.Empty;
    public TestDataType DataType { get; set; }
    public string? Unit { get; set; }
    public string? Specification { get; set; }
    public SampleTestStatus Status { get; set; }

    [Display(Name = "Numeric Result")]
    public decimal? NumericValue { get; set; }

    [Display(Name = "Text Result")]
    public string? TextValue { get; set; }

    [Display(Name = "Pass / Fail")]
    public bool? PassFailValue { get; set; }

    [StringLength(1000)]
    public string? Comments { get; set; }

    public TestResult? CurrentResult { get; set; }
    public List<ResultVersion> Versions { get; set; } = new();
}

public class CorrectResultViewModel
{
    public int TestResultId { get; set; }

    public decimal? NumericValue { get; set; }
    public string? TextValue { get; set; }
    public bool? PassFailValue { get; set; }

    [StringLength(1000)]
    public string? Comments { get; set; }

    [Required, StringLength(1000), Display(Name = "Reason for correction")]
    public string Reason { get; set; } = string.Empty;
}

public class ResultQueueViewModel
{
    public IReadOnlyList<SampleTest> Items { get; set; } = Array.Empty<SampleTest>();
}
