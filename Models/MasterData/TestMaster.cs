namespace PharmaLIMS.Models;

/// <summary>
/// Master definition of a laboratory test. Results are entered against this
/// definition and compared to the product specification limits.
/// </summary>
public class TestMaster : EntityBase
{
    /// <summary>Unique test code, e.g. "TST-pH".</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>Standard Test Procedure reference number.</summary>
    public string? StpReference { get; set; }

    /// <summary>Reporting unit, e.g. "pH", "%", "mg", "CFU/g".</summary>
    public string? Unit { get; set; }

    public TestDataType DataType { get; set; } = TestDataType.Numeric;

    public bool IsActive { get; set; } = true;

    public ICollection<SpecificationLimit> SpecificationLimits { get; set; } = new List<SpecificationLimit>();
    public ICollection<SampleTest> SampleTests { get; set; } = new List<SampleTest>();
}
