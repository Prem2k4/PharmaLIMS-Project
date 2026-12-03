using PharmaLIMS.Models;

namespace PharmaLIMS.Services;

public class DashboardKpis
{
    public int ReceivedToday { get; set; }
    public int InTesting { get; set; }
    public int UnderReview { get; set; }
    public int Overdue { get; set; }
    public int OpenOos { get; set; }
}

public class StatusCount
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class ProductTypeCount
{
    public string ProductType { get; set; } = string.Empty;
    public int Count { get; set; }
}

/// <summary>Dashboard aggregates: KPIs, charts and the urgent-samples list.</summary>
public interface IDashboardService
{
    Task<DashboardKpis> GetKpisAsync();
    Task<IReadOnlyList<StatusCount>> GetSamplesByStatusAsync();
    Task<IReadOnlyList<ProductTypeCount>> GetSamplesByProductTypeAsync();
    Task<IReadOnlyList<Sample>> GetUrgentSamplesAsync(int take = 10);
}
