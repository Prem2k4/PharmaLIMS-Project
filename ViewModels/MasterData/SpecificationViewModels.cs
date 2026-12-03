using System.ComponentModel.DataAnnotations;
using PharmaLIMS.Models;

namespace PharmaLIMS.ViewModels;

public class SpecificationIndexViewModel
{
    public List<Specification> Specifications { get; set; } = new();
    public List<Product> Products { get; set; } = new();
}

public class SpecificationDetailsViewModel
{
    public Specification Specification { get; set; } = null!;
    public List<TestMaster> AvailableTests { get; set; } = new();
    public List<Product> Products { get; set; } = new();
}

public class LimitRowViewModel
{
    public int TestMasterId { get; set; }
    public string TestName { get; set; } = string.Empty;
    public TestDataType DataType { get; set; }

    [Display(Name = "Min")]
    public decimal? MinValue { get; set; }

    [Display(Name = "Max")]
    public decimal? MaxValue { get; set; }

    [Display(Name = "Acceptance Text")]
    public string? AcceptanceText { get; set; }

    [StringLength(50)]
    public string? Unit { get; set; }
}

public class SpecificationLimitsFormViewModel
{
    public int SpecificationId { get; set; }
    public List<LimitRowViewModel> Rows { get; set; } = new();
}

public class ActivateSpecificationViewModel
{
    [Required, StringLength(1000)]
    public string Reason { get; set; } = string.Empty;
}

public class NewSpecificationVersionViewModel
{
    [Required, StringLength(1000)]
    public string ChangeReason { get; set; } = string.Empty;
}
