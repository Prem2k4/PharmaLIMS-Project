using System.Linq.Expressions;
using PharmaLIMS.Models;

namespace PharmaLIMS.Repositories;

/// <summary>Search criteria for the sample list page.</summary>
public class SampleSearchCriteria
{
    public string? SampleNumber { get; set; }
    public string? BatchNumber { get; set; }
    public int? ProductId { get; set; }
    public SampleStatus? Status { get; set; }
    public SamplePriority? Priority { get; set; }
    public SampleType? SampleType { get; set; }
    public DateTime? ReceivedFrom { get; set; }
    public DateTime? ReceivedTo { get; set; }
    public string SortBy { get; set; } = "ReceivedDate";
    public bool SortDescending { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 15;
}

/// <summary>Sample-specific data access beyond the generic repository.</summary>
public interface ISampleRepository : IRepository<Sample>
{
    /// <summary>Loads a sample with product, receiver and full status history.</summary>
    Task<Sample?> GetWithDetailsAsync(int id, CancellationToken ct = default);

    /// <summary>Loads a sample by its SMP-YYYY-NNNNNN number with details.</summary>
    Task<Sample?> GetBySampleNumberAsync(string sampleNumber, CancellationToken ct = default);

    /// <summary>Filtered, sorted, paged search used by the Samples list view.</summary>
    Task<(IReadOnlyList<Sample> Items, int TotalCount)> SearchAsync(SampleSearchCriteria criteria, CancellationToken ct = default);

    /// <summary>Generates the next sequential sample number for the given year.</summary>
    Task<string> GetNextSampleNumberAsync(int year, CancellationToken ct = default);
}
