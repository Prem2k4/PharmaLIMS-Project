using System.ComponentModel.DataAnnotations;
using PharmaLIMS.Models;

namespace PharmaLIMS.ViewModels;

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Product Type")]
    public ProductType ProductType { get; set; }

    [StringLength(50)]
    public string? Grade { get; set; }

    [StringLength(300)]
    public string? Supplier { get; set; }

    [StringLength(500), Display(Name = "Storage Condition")]
    public string? StorageCondition { get; set; }

    public bool IsActive { get; set; } = true;
}

public class TestMasterFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Name { get; set; } = string.Empty;

    [StringLength(100), Display(Name = "STP Reference")]
    public string? StpReference { get; set; }

    [StringLength(50)]
    public string? Unit { get; set; }

    [Display(Name = "Data Type")]
    public TestDataType DataType { get; set; } = TestDataType.Numeric;

    public bool IsActive { get; set; } = true;
}
