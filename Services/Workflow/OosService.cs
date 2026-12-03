using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class OosService : IOosService
{
    private readonly IUnitOfWork _uow;
    private readonly ISignatureService _signatures;
    private readonly ISampleService _samples;

    public OosService(IUnitOfWork uow, ISignatureService signatures, ISampleService samples)
    {
        _uow = uow;
        _signatures = signatures;
        _samples = samples;
    }

    private IQueryable<OosInvestigation> BaseQuery()
        => _uow.OosInvestigations.Query()
            .Include(o => o.Sample).ThenInclude(s => s.Product)
            .Include(o => o.TestResult)
            .Include(o => o.SampleTest).ThenInclude(t => t!.TestMaster)
            .Include(o => o.RegisteredBy)
            .Include(o => o.PhaseICompletedBy)
            .Include(o => o.SupervisorReviewedBy)
            .Include(o => o.ConcludedBy)
            .Include(o => o.QaApprovedBy);

    public async Task<IReadOnlyList<OosInvestigation>> GetAllAsync(OosStatus? status = null, int? sampleId = null)
    {
        var q = BaseQuery();
        if (status.HasValue) q = q.Where(o => o.Status == status.Value);
        if (sampleId.HasValue) q = q.Where(o => o.SampleId == sampleId.Value);
        return await q.OrderByDescending(o => o.RegisteredAt).ToListAsync();
    }

    public async Task<OosInvestigation?> GetByIdAsync(int id)
        => await BaseQuery().FirstOrDefaultAsync(o => o.Id == id);

    public Task<OosInvestigation?> GetOpenForSampleAsync(int sampleId)
        => BaseQuery().FirstOrDefaultAsync(o => o.SampleId == sampleId && o.Status != OosStatus.Closed);

    private async Task<OosInvestigation> GetTrackedAsync(int id)
        => await _uow.OosInvestigations.Query()
            .Include(o => o.Sample)
            .FirstOrDefaultAsync(o => o.Id == id)
           ?? throw new LimsException("OOS investigation not found.");

    public async Task StartPhaseIAsync(int id, User user)
    {
        var oos = await GetTrackedAsync(id);
        if (oos.Status != OosStatus.Registered)
            throw new LimsException($"Phase I can only start from Registered status (current: {oos.Status}).");
        oos.Status = OosStatus.PhaseIInvestigation;
        await _uow.SaveChangesAsync();
    }

    public async Task CompletePhaseIAsync(int id, string findings, User user)
    {
        if (string.IsNullOrWhiteSpace(findings))
            throw new LimsException("Phase I findings are required.");
        var oos = await GetTrackedAsync(id);
        if (oos.Status != OosStatus.PhaseIInvestigation)
            throw new LimsException("Complete Phase I before recording supervisor findings.");
        oos.PhaseIFindings = findings.Trim();
        oos.PhaseICompletedById = user.Id;
        oos.PhaseICompletedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync();
    }

    public async Task RecordSupervisorFindingsAsync(int id, string findings, User user)
    {
        if (string.IsNullOrWhiteSpace(findings))
            throw new LimsException("Supervisor findings are required.");
        var oos = await GetTrackedAsync(id);
        if (oos.PhaseICompletedAt is null)
            throw new LimsException("Phase I investigation must be completed first.");
        if (oos.Status is not (OosStatus.PhaseIInvestigation or OosStatus.SupervisorReview))
            throw new LimsException($"Cannot record supervisor findings in status {oos.Status}.");
        oos.SupervisorFindings = findings.Trim();
        oos.SupervisorReviewedById = user.Id;
        oos.SupervisorReviewedAt = DateTime.UtcNow;
        oos.Status = OosStatus.SupervisorReview;
        await _uow.SaveChangesAsync();
    }

    public async Task RecordConclusionAsync(int id, string conclusion, User user)
    {
        if (string.IsNullOrWhiteSpace(conclusion))
            throw new LimsException("A conclusion is required.");
        var oos = await GetTrackedAsync(id);
        if (oos.SupervisorReviewedAt is null)
            throw new LimsException("Supervisor review must be completed first.");
        if (oos.Status != OosStatus.SupervisorReview)
            throw new LimsException($"Cannot record a conclusion in status {oos.Status}.");
        oos.Conclusion = conclusion.Trim();
        oos.ConcludedById = user.Id;
        oos.ConcludedAt = DateTime.UtcNow;
        oos.Status = OosStatus.Conclusion;
        await _uow.SaveChangesAsync();
    }

    public async Task<OosInvestigation> QaApproveAsync(int id, OosQualityDecision decision, string reason,
        string password, User user, string? ip = null)
    {
        if (decision == OosQualityDecision.Pending)
            throw new LimsException("A quality decision (BatchAccepted / BatchRejected) is required.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new LimsException("A reason is required for the quality decision.");

        var oos = await GetTrackedAsync(id);
        if (oos.Status != OosStatus.Conclusion)
            throw new LimsException($"QA approval requires Conclusion status (current: {oos.Status}).");

        var signature = await _signatures.SignAsync(user.Id, password, "QA Concurrence",
            nameof(OosInvestigation), oos.Id, ip);

        oos.QaApprovedById = user.Id;
        oos.QaApprovedAt = DateTime.UtcNow;
        oos.QaSignatureId = signature.Id;
        oos.QualityDecision = decision;
        oos.QualityDecisionReason = reason.Trim();
        oos.Status = OosStatus.Closed;

        var sample = oos.Sample;
        if (sample.Status == SampleStatus.OosInvestigation)
        {
            if (decision == OosQualityDecision.BatchAccepted)
                _samples.Transition(sample, SampleStatus.UnderReview, user,
                    $"OOS closed — batch accepted: {reason.Trim()}", DateTime.UtcNow);
            else
                _samples.Transition(sample, SampleStatus.Rejected, user,
                    $"OOS closed — batch rejected: {reason.Trim()}", DateTime.UtcNow);
        }

        await _uow.SaveChangesAsync();
        return oos;
    }
}
