using PharmaLIMS.Models;

namespace PharmaLIMS.Services;

/// <summary>Second-person review of completed results (electronic signature required).</summary>
public interface IReviewService
{
    /// <summary>Completed tests awaiting a review decision.</summary>
    Task<IReadOnlyList<SampleTest>> GetQueueAsync();

    Task<SampleTest> GetForReviewAsync(int sampleTestId);

    /// <summary>
    /// Records a review decision. Password re-entry creates the electronic
    /// signature. The reviewer must differ from the analyst who entered the result.
    /// </summary>
    Task<ReviewRecord> ReviewAsync(int sampleTestId, ReviewAction action, string? comment,
        string password, User user, string? ip = null);
}
