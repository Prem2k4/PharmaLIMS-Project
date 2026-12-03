using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class ReviewService : IReviewService
{
    private readonly IUnitOfWork _uow;
    private readonly ISignatureService _signatures;
    private readonly ISampleService _samples;

    public ReviewService(IUnitOfWork uow, ISignatureService signatures, ISampleService samples)
    {
        _uow = uow;
        _signatures = signatures;
        _samples = samples;
    }

    public async Task<IReadOnlyList<SampleTest>> GetQueueAsync()
    {
        // Latest review per test must not be an approval.
        var tests = await _uow.SampleTests.Query()
            .Include(t => t.Sample).ThenInclude(s => s.Product)
            .Include(t => t.TestMaster)
            .Include(t => t.Analyst)
            .Include(t => t.CurrentResult)
            .Include(t => t.Reviews)
            .Where(t => t.Status == SampleTestStatus.Completed && t.CurrentResult != null)
            .ToListAsync();

        return tests
            .Where(t => t.Reviews.Count == 0 ||
                        t.Reviews.OrderByDescending(r => r.ReviewedAt).First().Action != ReviewAction.Approve)
            .OrderBy(t => t.Sample.DueDate ?? DateTime.MaxValue)
            .ToList();
    }

    public async Task<SampleTest> GetForReviewAsync(int sampleTestId)
        => await _uow.SampleTests.Query()
            .Include(t => t.Sample).ThenInclude(s => s.Product)
            .Include(t => t.TestMaster)
            .Include(t => t.SpecificationLimit)
            .Include(t => t.Analyst)
            .Include(t => t.CurrentResult)!.ThenInclude(r => r!.Versions)
           .Include(t => t.Reviews).ThenInclude(r => r.Reviewer)
            .FirstOrDefaultAsync(t => t.Id == sampleTestId)
           ?? throw new LimsException("Sample test not found.");

    public async Task<ReviewRecord> ReviewAsync(int sampleTestId, ReviewAction action, string? comment,
        string password, User user, string? ip = null)
    {
        var test = await _uow.SampleTests.Query()
            .Include(t => t.Sample)
            .Include(t => t.CurrentResult)
            .FirstOrDefaultAsync(t => t.Id == sampleTestId)
            ?? throw new LimsException("Sample test not found.");

        if (test.Status != SampleTestStatus.Completed || test.CurrentResult is null)
            throw new LimsException("Only completed tests with results can be reviewed.");

        if (test.CurrentResult.EnteredById == user.Id)
            throw new LimsException("The reviewer must be different from the analyst who entered the result.");

        if (action != ReviewAction.Approve && string.IsNullOrWhiteSpace(comment))
            throw new LimsException("A comment is mandatory when rejecting or requesting a retest.");

        var signature = await _signatures.SignAsync(user.Id, password, "Reviewed by",
            nameof(SampleTest), test.Id, ip);

        var review = new ReviewRecord
        {
            SampleTestId = test.Id,
            ReviewerId = user.Id,
            Action = action,
            Comment = comment,
            ReviewedAt = DateTime.UtcNow,
            SignatureId = signature.Id
        };
        await _uow.ReviewRecords.AddAsync(review);

        if (action == ReviewAction.RequestRetest)
        {
            test.Status = SampleTestStatus.Assigned;
            test.CompletedAt = null;
            if (test.Sample.Status == SampleStatus.UnderReview)
                _samples.Transition(test.Sample, SampleStatus.InTesting, user,
                    $"Retest requested: {comment}", DateTime.UtcNow);
        }
        else if (action == ReviewAction.Reject)
        {
            test.Status = SampleTestStatus.Cancelled;
        }

        await _uow.SaveChangesAsync();
        return review;
    }
}
