using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class ApprovalService : IApprovalService
{
    private readonly IUnitOfWork _uow;
    private readonly ISignatureService _signatures;
    private readonly ISampleService _samples;

    public ApprovalService(IUnitOfWork uow, ISignatureService signatures, ISampleService samples)
    {
        _uow = uow;
        _signatures = signatures;
        _samples = samples;
    }

    public async Task<IReadOnlyList<Sample>> GetQueueAsync()
        => await _uow.Samples.Query()
            .Include(s => s.Product)
            .Where(s => s.Status == SampleStatus.UnderReview)
            .OrderBy(s => s.DueDate ?? DateTime.MaxValue)
            .ToListAsync();

    public async Task<Sample> GetForApprovalAsync(int sampleId)
        => await _uow.Samples.GetWithDetailsAsync(sampleId)
           ?? throw new LimsException("Sample not found.");

    public async Task<ApprovalRecord> DecideAsync(int sampleId, ApprovalDecision decision, string? comment,
        string password, User user, string? ip = null)
    {
        var sample = await _uow.Samples.Query()
            .Include(s => s.Tests).ThenInclude(t => t.CurrentResult)
            .Include(s => s.OosInvestigations)
            .FirstOrDefaultAsync(s => s.Id == sampleId)
            ?? throw new LimsException("Sample not found.");

        if (sample.Status != SampleStatus.UnderReview)
            throw new LimsException($"Sample is {sample.Status}; only UnderReview samples can be approved.");

        // GxP rule: approval is blocked while any OOS investigation is open.
        if (sample.OosInvestigations.Any(o => o.Status != OosStatus.Closed))
            throw new LimsException("Approval is blocked: an OOS investigation is still open for this sample.");

        // Approver must differ from every analyst who entered a result.
        var analystIds = sample.Tests
            .Where(t => t.CurrentResult is not null)
            .Select(t => t.CurrentResult!.EnteredById)
            .Distinct()
            .ToList();
        if (analystIds.Contains(user.Id))
            throw new LimsException("The approver must be different from the analyst(s) who entered the results.");

        if (decision == ApprovalDecision.Rejected && string.IsNullOrWhiteSpace(comment))
            throw new LimsException("A comment is mandatory when rejecting a sample.");

        var signature = await _signatures.SignAsync(user.Id, password,
            decision == ApprovalDecision.Approved ? "Approved by" : "Rejected by",
            nameof(Sample), sample.Id, ip);

        var record = new ApprovalRecord
        {
            SampleId = sample.Id,
            ApproverId = user.Id,
            Decision = decision,
            Comment = comment,
            DecidedAt = DateTime.UtcNow,
            SignatureId = signature.Id
        };
        await _uow.ApprovalRecords.AddAsync(record);

        _samples.Transition(sample,
            decision == ApprovalDecision.Approved ? SampleStatus.Approved : SampleStatus.Rejected,
            user,
            comment ?? (decision == ApprovalDecision.Approved ? "Approved" : "Rejected"),
            DateTime.UtcNow);

        await _uow.SaveChangesAsync();
        return record;
    }
}
