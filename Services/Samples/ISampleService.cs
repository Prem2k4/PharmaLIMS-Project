using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <summary>Input for the sample login (registration) form.</summary>
public class SampleLoginInput
{
    public int ProductId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public string? Supplier { get; set; }
    public SampleType SampleType { get; set; } = SampleType.Incoming;
    public decimal Quantity { get; set; }
    public string? Unit { get; set; }
    public DateTime? ReceivedDate { get; set; }
    public SamplePriority Priority { get; set; } = SamplePriority.Routine;
    public DateTime? DueDate { get; set; }
}

/// <summary>
/// Sample lifecycle: login, acceptance, rejection, hold, test assignment
/// from the active specification, and status transitions.
/// </summary>
public interface ISampleService
{
    Task<(IReadOnlyList<Sample> Items, int Total)> SearchAsync(SampleSearchCriteria criteria);
    Task<Sample?> GetByIdAsync(int id);
    Task<Sample> GetDetailsAsync(int id);
    Task<Sample?> GetByNumberAsync(string sampleNumber);

    /// <summary>Registers a new sample (SMP-YYYY-NNNNNN) in Registered status.</summary>
    Task<Sample> LoginAsync(SampleLoginInput input, User user, string? ip = null);

    Task AcceptAsync(int sampleId, User user, string? ip = null);
    Task RejectAsync(int sampleId, string reason, User user, string? ip = null);
    Task HoldAsync(int sampleId, string reason, User user, string? ip = null);
    Task ResumeAsync(int sampleId, string reason, User user, string? ip = null);

    /// <summary>
    /// Generates Pending SampleTests from the product's active specification
    /// and moves the sample Accepted → Allotted.
    /// </summary>
    Task AssignTestsAsync(int sampleId, User user, string? ip = null);

    /// <summary>Transitions a sample status, enforcing the allowed-transition map.</summary>
    void Transition(Sample sample, SampleStatus to, User user, string? reason, DateTime at);
}
