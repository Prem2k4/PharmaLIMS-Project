using PharmaLIMS.Models;

namespace PharmaLIMS.Services;

/// <summary>Final approval of reviewed samples (electronic signature required).</summary>
public interface IApprovalService
{
    /// <summary>Samples in UnderReview status awaiting an approver decision.</summary>
    Task<IReadOnlyList<Sample>> GetQueueAsync();

    Task<Sample> GetForApprovalAsync(int sampleId);

    /// <summary>
    /// Approves or rejects a sample. Blocked while an OOS investigation is open.
    /// The approver must differ from every analyst who entered results.
    /// </summary>
    Task<ApprovalRecord> DecideAsync(int sampleId, ApprovalDecision decision, string? comment,
        string password, User user, string? ip = null);
}
