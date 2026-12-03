using PharmaLIMS.Models;

namespace PharmaLIMS.Services;

/// <summary>Data required to render a Certificate of Analysis.</summary>
public class CoaData
{
    public string CompanyName { get; set; } = string.Empty;
    public string CompanyAddress { get; set; } = string.Empty;
    public string FooterText { get; set; } = string.Empty;

    public string SampleNumber { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string ProductCode { get; set; } = string.Empty;
    public string BatchNumber { get; set; } = string.Empty;
    public string SampleType { get; set; } = string.Empty;
    public DateTime ReceivedDate { get; set; }
    public DateTime GeneratedAt { get; set; }
    public string? ApproverName { get; set; }
    public DateTime? ApprovedAt { get; set; }

    public List<CoaTestRow> Tests { get; set; } = new();
}

public class CoaTestRow
{
    public string TestName { get; set; } = string.Empty;
    public string? Specification { get; set; }
    public string Result { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
}

/// <summary>
/// Certificate of Analysis generation. Only fully approved samples qualify.
/// Generating a COA transitions the sample Approved → Reported.
/// </summary>
public interface ICoaService
{
    /// <summary>Loads COA data for an approved/reported sample; null if not eligible.</summary>
    Task<CoaData?> GetCoaDataAsync(int sampleId);

    /// <summary>Renders the COA as a PDF byte array.</summary>
    Task<byte[]> GeneratePdfAsync(int sampleId);

    /// <summary>Generates the COA and marks the sample Reported.</summary>
    Task<byte[]> IssueAsync(int sampleId, User user);
}
