namespace PharmaLIMS.Models;

/// <summary>
/// Append-only record of every sample status transition (ALCOA+ attributable).
/// Written by services on each transition; never edited or deleted.
/// </summary>
public class SampleStatusHistory
{
    public int Id { get; set; }

    public int SampleId { get; set; }
    public Sample Sample { get; set; } = null!;

    public SampleStatus FromStatus { get; set; }

    public SampleStatus ToStatus { get; set; }

    public int ChangedById { get; set; }
    public User ChangedBy { get; set; } = null!;

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    public string? Reason { get; set; }
}
