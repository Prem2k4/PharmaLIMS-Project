namespace PharmaLIMS.Models;

/// <summary>
/// Record of an electronic signature (21 CFR Part 11 style). Created only
/// after successful password re-entry; binds user, meaning, timestamp and record.
/// </summary>
public class ElectronicSignature : EntityBase
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>Signature meaning, e.g. "Result Review", "Final Approval".</summary>
    public string Meaning { get; set; } = string.Empty;

    /// <summary>Entity type that was signed, e.g. "SampleTest", "Sample".</summary>
    public string EntityType { get; set; } = string.Empty;

    public int EntityId { get; set; }

    public DateTime SignedAt { get; set; } = DateTime.UtcNow;

    public string? IpAddress { get; set; }
}
