using PharmaLIMS.Models;
using PharmaLIMS.Services;

namespace PharmaLIMS.Services;

public class TurnaroundRow
{
    public string SampleNumber { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string BatchNumber { get; set; } = string.Empty;
    public DateTime ReceivedDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public double? TurnaroundDays { get; set; }
    public string Status { get; set; } = string.Empty;
}

/// <summary>Operational reports with CSV export.</summary>
public interface IReportService
{
    Task<IReadOnlyList<Sample>> SampleStatusReportAsync(DateTime? from, DateTime? to,
        int? productId, SampleStatus? status);

    Task<IReadOnlyList<TurnaroundRow>> TurnaroundReportAsync(DateTime? from, DateTime? to);
    Task<IReadOnlyList<AnalystWorkloadItem>> AnalystWorkloadReportAsync();
    Task<IReadOnlyList<OosInvestigation>> OosReportAsync(DateTime? from, DateTime? to);

    /// <summary>Renders one of the reports as CSV.</summary>
    Task<string> ExportCsvAsync(string report, DateTime? from, DateTime? to,
        int? productId, SampleStatus? status);
}
