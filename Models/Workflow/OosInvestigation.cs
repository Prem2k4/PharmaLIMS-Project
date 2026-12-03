namespace PharmaLIMS.Models;

/// <summary>
/// Out-of-Specification investigation. Auto-created when a result fails its
/// specification. An OOS does NOT auto-reject the batch; the quality decision
/// is recorded explicitly by QA at closure.
/// </summary>
public class OosInvestigation : EntityBase
{
    public int SampleId { get; set; }
    public Sample Sample { get; set; } = null!;

    /// <summary>Result that triggered the OOS, when applicable.</summary>
    public int? TestResultId { get; set; }
    public TestResult? TestResult { get; set; }

    public int? SampleTestId { get; set; }
    public SampleTest? SampleTest { get; set; }

    public OosStatus Status { get; set; } = OosStatus.Registered;

    public int RegisteredById { get; set; }
    public User RegisteredBy { get; set; } = null!;

    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

    public string? PhaseIFindings { get; set; }

    public int? PhaseICompletedById { get; set; }
    public User? PhaseICompletedBy { get; set; }

    public DateTime? PhaseICompletedAt { get; set; }

    public string? SupervisorFindings { get; set; }

    public int? SupervisorReviewedById { get; set; }
    public User? SupervisorReviewedBy { get; set; }

    public DateTime? SupervisorReviewedAt { get; set; }

    public string? Conclusion { get; set; }

    public int? ConcludedById { get; set; }
    public User? ConcludedBy { get; set; }

    public DateTime? ConcludedAt { get; set; }

    public int? QaApprovedById { get; set; }
    public User? QaApprovedBy { get; set; }

    public DateTime? QaApprovedAt { get; set; }

    /// <summary>Electronic signature authorising the QA quality decision.</summary>
    public int? QaSignatureId { get; set; }
    public ElectronicSignature? QaSignature { get; set; }

    public OosQualityDecision QualityDecision { get; set; } = OosQualityDecision.Pending;

    public string? QualityDecisionReason { get; set; }
}
