namespace PharmaLIMS.Models;

/// <summary>Acceptance criteria for a single test within a specification version.</summary>
public class SpecificationLimit : EntityBase
{
    public int SpecificationId { get; set; }
    public Specification Specification { get; set; } = null!;

    public int TestMasterId { get; set; }
    public TestMaster TestMaster { get; set; } = null!;

    /// <summary>Lower acceptance bound for numeric tests.</summary>
    public decimal? MinValue { get; set; }

    /// <summary>Upper acceptance bound for numeric tests.</summary>
    public decimal? MaxValue { get; set; }

    /// <summary>Acceptance text for Text/PassFail tests, e.g. "Conforms".</summary>
    public string? AcceptanceText { get; set; }

    /// <summary>Unit override; falls back to TestMaster.Unit when null.</summary>
    public string? Unit { get; set; }
}
