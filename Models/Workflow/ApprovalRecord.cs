namespace PharmaLIMS.Models;

/// <summary>Final QA approval/rejection decision on a fully reviewed sample.</summary>
public class ApprovalRecord : EntityBase
{
    public int SampleId { get; set; }
    public Sample Sample { get; set; } = null!;

    public int ApproverId { get; set; }
    public User Approver { get; set; } = null!;

    public ApprovalDecision Decision { get; set; }

    public string? Comment { get; set; }

    public DateTime DecidedAt { get; set; } = DateTime.UtcNow;

    /// <summary>The electronic signature authorising this decision.</summary>
    public int? SignatureId { get; set; }
    public ElectronicSignature? Signature { get; set; }
}
