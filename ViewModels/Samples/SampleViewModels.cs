using System.ComponentModel.DataAnnotations;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.ViewModels;

public class SampleListViewModel
{
    public SampleSearchCriteria Criteria { get; set; } = new();
    public IReadOnlyList<Sample> Items { get; set; } = Array.Empty<Sample>();
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)Math.Max(1, Criteria.PageSize));
    public List<Product> Products { get; set; } = new();
}

public class SampleLoginViewModel
{
    [Required, Display(Name = "Product")]
    public int ProductId { get; set; }

    [Required, StringLength(100), Display(Name = "Batch / Lot Number")]
    public string BatchNumber { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Supplier { get; set; }

    [Display(Name = "Sample Type")]
    public SampleType SampleType { get; set; } = SampleType.Incoming;

    [Required, Range(0.0001, double.MaxValue)]
    public decimal Quantity { get; set; } = 500;

    [StringLength(30)]
    public string? Unit { get; set; } = "g";

    [Display(Name = "Received Date")]
    public DateTime? ReceivedDate { get; set; } = DateTime.Now;

    [Display(Name = "Priority")]
    public SamplePriority Priority { get; set; } = SamplePriority.Routine;

    [Display(Name = "Due Date")]
    public DateTime? DueDate { get; set; }

    public List<Product> Products { get; set; } = new();
}

public class SampleActionViewModel
{
    public int SampleId { get; set; }

    [StringLength(1000)]
    public string? Reason { get; set; }
}

public class SampleDetailsViewModel
{
    public Sample Sample { get; set; } = null!;
    public List<Product> Products { get; set; } = new();
    public bool HasOpenOos { get; set; }
}
