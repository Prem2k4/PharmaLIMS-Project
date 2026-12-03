using System.ComponentModel.DataAnnotations;
using PharmaLIMS.Services;

namespace PharmaLIMS.ViewModels;

public class AllotmentIndexViewModel
{
    public IReadOnlyList<AnalystWorkloadItem> Workload { get; set; } = Array.Empty<AnalystWorkloadItem>();
    public IReadOnlyList<PharmaLIMS.Models.SampleTest> PendingTests { get; set; } = Array.Empty<PharmaLIMS.Models.SampleTest>();
}

public class AssignTestViewModel
{
    public int SampleTestId { get; set; }

    [Required, Display(Name = "Analyst")]
    public int AnalystId { get; set; }

    public List<PharmaLIMS.Models.User> Analysts { get; set; } = new();
    public PharmaLIMS.Models.SampleTest? Test { get; set; }
}
