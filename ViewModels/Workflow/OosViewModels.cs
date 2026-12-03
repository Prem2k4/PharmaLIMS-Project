using System.ComponentModel.DataAnnotations;
using PharmaLIMS.Models;

namespace PharmaLIMS.ViewModels;

public class OosIndexViewModel
{
    public IReadOnlyList<OosInvestigation> Items { get; set; } = Array.Empty<OosInvestigation>();
    public OosStatus? StatusFilter { get; set; }
}

public class OosStageViewModel
{
    public int Id { get; set; }

    [StringLength(2000)]
    public string? Findings { get; set; }

    [StringLength(2000)]
    public string? Conclusion { get; set; }

    [Display(Name = "Quality Decision")]
    public OosQualityDecision Decision { get; set; } = OosQualityDecision.Pending;

    [StringLength(1000)]
    public string? Reason { get; set; }

    [Required, DataType(DataType.Password), Display(Name = "Re-enter password to sign (QA approval only)")]
    public string? Password { get; set; }
}
