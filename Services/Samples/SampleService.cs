using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <summary>Allowed sample status transitions (anything else is rejected).</summary>
public static class SampleWorkflow
{
    private static readonly Dictionary<SampleStatus, SampleStatus[]> Allowed = new()
    {
        [SampleStatus.Registered] = new[] { SampleStatus.Accepted, SampleStatus.Rejected },
        [SampleStatus.Accepted] = new[] { SampleStatus.Allotted, SampleStatus.OnHold, SampleStatus.Rejected },
        [SampleStatus.Allotted] = new[] { SampleStatus.InTesting, SampleStatus.OnHold },
        [SampleStatus.InTesting] = new[] { SampleStatus.UnderReview, SampleStatus.OosInvestigation, SampleStatus.OnHold },
        [SampleStatus.UnderReview] = new[] { SampleStatus.Approved, SampleStatus.Rejected, SampleStatus.OosInvestigation, SampleStatus.InTesting, SampleStatus.OnHold },
        [SampleStatus.OosInvestigation] = new[] { SampleStatus.UnderReview, SampleStatus.Rejected, SampleStatus.OnHold },
        [SampleStatus.OnHold] = new[] { SampleStatus.Accepted, SampleStatus.Rejected },
        [SampleStatus.Approved] = new[] { SampleStatus.Reported },
        [SampleStatus.Rejected] = Array.Empty<SampleStatus>(),
        [SampleStatus.Reported] = Array.Empty<SampleStatus>(),
    };

    public static bool CanTransition(SampleStatus from, SampleStatus to)
        => from == to || (Allowed.TryGetValue(from, out var targets) && targets.Contains(to));

    public static void Ensure(SampleStatus from, SampleStatus to)
    {
        if (!CanTransition(from, to))
            throw new LimsException($"Invalid status transition: {from} → {to}.");
    }
}

/// <inheritdoc />
public class SampleService : ISampleService
{
    private readonly IUnitOfWork _uow;

    public SampleService(IUnitOfWork uow) => _uow = uow;

    public async Task<(IReadOnlyList<Sample> Items, int Total)> SearchAsync(SampleSearchCriteria criteria)
        => await _uow.Samples.SearchAsync(criteria);

    public Task<Sample?> GetByIdAsync(int id)
        => _uow.Samples.GetWithDetailsAsync(id);

    public async Task<Sample> GetDetailsAsync(int id)
        => await _uow.Samples.GetWithDetailsAsync(id)
           ?? throw new LimsException("Sample not found.");

    public Task<Sample?> GetByNumberAsync(string sampleNumber)
        => _uow.Samples.GetBySampleNumberAsync(sampleNumber);

    public async Task<Sample> LoginAsync(SampleLoginInput input, User user, string? ip = null)
    {
        if (input.Quantity <= 0)
            throw new LimsException("Quantity must be greater than zero.");
        if (string.IsNullOrWhiteSpace(input.BatchNumber))
            throw new LimsException("Batch number is required.");

        var product = await _uow.Products.GetByIdAsync(input.ProductId)
            ?? throw new LimsException("Product not found.");
        if (!product.IsActive)
            throw new LimsException($"Product '{product.Code}' is inactive.");

        var sample = new Sample
        {
            SampleNumber = await _uow.Samples.GetNextSampleNumberAsync(DateTime.UtcNow.Year),
            ProductId = input.ProductId,
            BatchNumber = input.BatchNumber.Trim(),
            Supplier = input.Supplier,
            SampleType = input.SampleType,
            Quantity = input.Quantity,
            Unit = input.Unit,
            ReceivedDate = input.ReceivedDate ?? DateTime.UtcNow,
            ReceivedById = user.Id,
            Priority = input.Priority,
            DueDate = input.DueDate,
            Status = SampleStatus.Registered
        };

        sample.StatusHistory.Add(new SampleStatusHistory
        {
            FromStatus = SampleStatus.Registered,
            ToStatus = SampleStatus.Registered,
            ChangedById = user.Id,
            ChangedAt = DateTime.UtcNow,
            Reason = "Sample logged"
        });

        await _uow.Samples.AddAsync(sample);
        await _uow.SaveChangesAsync();
        return sample;
    }

    public Task AcceptAsync(int sampleId, User user, string? ip = null)
        => ChangeStatusAsync(sampleId, SampleStatus.Accepted, user, "Sample accepted for testing", ip);

    public Task RejectAsync(int sampleId, string reason, User user, string? ip = null)
        => ChangeStatusAsync(sampleId, SampleStatus.Rejected, user, reason, ip, required: true);

    public Task HoldAsync(int sampleId, string reason, User user, string? ip = null)
        => ChangeStatusAsync(sampleId, SampleStatus.OnHold, user, reason, ip, required: true);

    public Task ResumeAsync(int sampleId, string reason, User user, string? ip = null)
        => ChangeStatusAsync(sampleId, SampleStatus.Accepted, user, reason, ip, required: true);

    private async Task ChangeStatusAsync(int sampleId, SampleStatus to, User user,
        string? reason, string? ip, bool required = false)
    {
        if (required && string.IsNullOrWhiteSpace(reason))
            throw new LimsException("A reason is mandatory for this action.");

        var sample = await _uow.Samples.GetByIdAsync(sampleId)
            ?? throw new LimsException("Sample not found.");

        Transition(sample, to, user, reason, DateTime.UtcNow);
        await _uow.SaveChangesAsync();
    }

    public void Transition(Sample sample, SampleStatus to, User user, string? reason, DateTime at)
    {
        SampleWorkflow.Ensure(sample.Status, to);
        var from = sample.Status;
        sample.Status = to;
        if (to is SampleStatus.Rejected or SampleStatus.OnHold)
            sample.StatusReason = reason;
        sample.StatusHistory.Add(new SampleStatusHistory
        {
            SampleId = sample.Id,
            FromStatus = from,
            ToStatus = to,
            ChangedById = user.Id,
            ChangedAt = at,
            Reason = reason
        });
    }

    public async Task AssignTestsAsync(int sampleId, User user, string? ip = null)
    {
        var sample = await _uow.Samples.Query()
            .Include(s => s.Product)
            .Include(s => s.Tests)
            .FirstOrDefaultAsync(s => s.Id == sampleId)
            ?? throw new LimsException("Sample not found.");

        if (sample.Tests.Count > 0)
            throw new LimsException("Tests have already been assigned to this sample.");

        var spec = await _uow.Specifications.Query()
            .Include(s => s.Limits)
            .FirstOrDefaultAsync(s => s.ProductId == sample.ProductId && s.Status == SpecificationStatus.Active)
            ?? throw new LimsException(
                $"No active specification exists for product '{sample.Product.Code}'. Create and activate one first.");

        if (spec.Limits.Count == 0)
            throw new LimsException("The active specification has no test limits defined.");

        foreach (var limit in spec.Limits)
        {
            sample.Tests.Add(new SampleTest
            {
                TestMasterId = limit.TestMasterId,
                SpecificationLimitId = limit.Id,
                Status = SampleTestStatus.Pending
            });
        }

        Transition(sample, SampleStatus.Allotted, user, "Tests assigned from active specification", DateTime.UtcNow);
        await _uow.SaveChangesAsync();
    }
}
