namespace PharmaLIMS.Models;

/// <summary>
/// A physical sample registered in the LIMS. SampleNumber is generated as
/// SMP-YYYY-NNNNNN at login. Every status transition is recorded in
/// SampleStatusHistory.
/// </summary>
public class Sample : EntityBase
{
    /// <summary>e.g. "SMP-2026-000123". Unique.</summary>
    public string SampleNumber { get; set; } = string.Empty;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    /// <summary>Manufacturer's batch/lot number.</summary>
    public string BatchNumber { get; set; } = string.Empty;

    public string? Supplier { get; set; }

    public SampleType SampleType { get; set; } = SampleType.Incoming;

    public decimal Quantity { get; set; }
    public string? Unit { get; set; }

    public DateTime ReceivedDate { get; set; } = DateTime.UtcNow;

    /// <summary>Receptionist user who logged the sample.</summary>
    public int ReceivedById { get; set; }
    public User ReceivedBy { get; set; } = null!;

    public SamplePriority Priority { get; set; } = SamplePriority.Routine;

    public DateTime? DueDate { get; set; }

    public SampleStatus Status { get; set; } = SampleStatus.Registered;

    /// <summary>Reason recorded for rejection/hold transitions.</summary>
    public string? StatusReason { get; set; }

    public ICollection<SampleStatusHistory> StatusHistory { get; set; } = new List<SampleStatusHistory>();
    public ICollection<SampleTest> Tests { get; set; } = new List<SampleTest>();
    public ICollection<OosInvestigation> OosInvestigations { get; set; } = new List<OosInvestigation>();
    public ICollection<ApprovalRecord> Approvals { get; set; } = new List<ApprovalRecord>();
}
