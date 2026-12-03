using PharmaLIMS.Services;

namespace PharmaLIMS.ViewModels;

public class AuditIndexViewModel
{
    public AuditSearchCriteria Criteria { get; set; } = new();
    public IReadOnlyList<PharmaLIMS.Models.AuditTrail> Items { get; set; } = Array.Empty<PharmaLIMS.Models.AuditTrail>();
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)Math.Max(1, Criteria.PageSize));
    public List<string> EntityNames { get; set; } = new();
    public List<string> UserNames { get; set; } = new();
}

public class ReportIndexViewModel
{
    public string Report { get; set; } = "sample-status";
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int? ProductId { get; set; }
    public PharmaLIMS.Models.SampleStatus? Status { get; set; }
    public List<PharmaLIMS.Models.Product> Products { get; set; } = new();
    public object? Result { get; set; }
}

public class DashboardViewModel
{
    public Services.DashboardKpis Kpis { get; set; } = new();
    public IReadOnlyList<Services.StatusCount> StatusCounts { get; set; } = Array.Empty<Services.StatusCount>();
    public IReadOnlyList<Services.ProductTypeCount> ProductTypeCounts { get; set; } = Array.Empty<Services.ProductTypeCount>();
    public IReadOnlyList<PharmaLIMS.Models.Sample> UrgentSamples { get; set; } = Array.Empty<PharmaLIMS.Models.Sample>();
}
