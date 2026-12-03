using PharmaLIMS.Models;

namespace PharmaLIMS.Services;

/// <summary>
/// OOS investigation workflow:
/// Registered → Phase I → Supervisor review → Conclusion → QA approval → Closed.
/// Closing does not auto-reject the batch — the QA quality decision is recorded.
/// </summary>
public interface IOosService
{
    Task<IReadOnlyList<OosInvestigation>> GetAllAsync(OosStatus? status = null, int? sampleId = null);
    Task<OosInvestigation?> GetByIdAsync(int id);
    Task<OosInvestigation?> GetOpenForSampleAsync(int sampleId);

    Task StartPhaseIAsync(int id, User user);
    Task CompletePhaseIAsync(int id, string findings, User user);
    Task RecordSupervisorFindingsAsync(int id, string findings, User user);
    Task RecordConclusionAsync(int id, string conclusion, User user);

    /// <summary>
    /// QA sign-off with electronic signature. Records the batch quality decision
    /// and returns the sample to UnderReview (BatchAccepted) or Rejected (BatchRejected).
    /// </summary>
    Task<OosInvestigation> QaApproveAsync(int id, OosQualityDecision decision, string reason,
        string password, User user, string? ip = null);
}
