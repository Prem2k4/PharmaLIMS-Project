namespace PharmaLIMS.Models;

/// <summary>
/// A versioned acceptance specification attached to a product. Only one
/// version may be Active at a time; Approved versions are immutable.
/// </summary>
public class Specification : EntityBase
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    /// <summary>Monotonically increasing version number per product.</summary>
    public int Version { get; set; } = 1;

    public SpecificationStatus Status { get; set; } = SpecificationStatus.Draft;

    public DateTime? EffectiveDate { get; set; }
    public DateTime? ApprovedAt { get; set; }

    /// <summary>Approver's electronic signature for this specification version.</summary>
    public int? ApprovalSignatureId { get; set; }

    public string? ChangeReason { get; set; }

    public ICollection<SpecificationLimit> Limits { get; set; } = new List<SpecificationLimit>();
}
