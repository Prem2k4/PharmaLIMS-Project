namespace PharmaLIMS.Models;

/// <summary>
/// A reviewer's decision on a completed sample test. Requires an electronic
/// signature (password re-entry) at creation time.
/// </summary>
public class ReviewRecord : EntityBase
{
    public int SampleTestId { get; set; }
    public SampleTest SampleTest { get; set; } = null!;

    public int ReviewerId { get; set; }
    public User Reviewer { get; set; } = null!;

    public ReviewAction Action { get; set; }

    /// <summary>Mandatory comment, especially for Reject / RequestRetest.</summary>
    public string? Comment { get; set; }

    public DateTime ReviewedAt { get; set; } = DateTime.UtcNow;

    /// <summary>The electronic signature authorising this review.</summary>
    public int? SignatureId { get; set; }
    public ElectronicSignature? Signature { get; set; }
}
