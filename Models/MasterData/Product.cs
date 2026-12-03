namespace PharmaLIMS.Models;

/// <summary>
/// Product/material master record. GxP records are soft-deleted only.
/// </summary>
public class Product : EntityBase
{
    /// <summary>Unique human-readable material code, e.g. "RM-PARA-001".</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public ProductType ProductType { get; set; }

    /// <summary>Pharmacopoeial/technical grade, e.g. "IP", "USP", "LR".</summary>
    public string? Grade { get; set; }

    public string? Supplier { get; set; }

    /// <summary>e.g. "Store at 2-8°C protected from light".</summary>
    public string? StorageCondition { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Specification> Specifications { get; set; } = new List<Specification>();
    public ICollection<Sample> Samples { get; set; } = new List<Sample>();
}
