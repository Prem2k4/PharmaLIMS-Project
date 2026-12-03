using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class ResultService : IResultService
{
    private readonly IUnitOfWork _uow;
    private readonly ISpecificationService _specs;
    private readonly ISampleService _samples;

    public ResultService(IUnitOfWork uow, ISpecificationService specs, ISampleService samples)
    {
        _uow = uow;
        _specs = specs;
        _samples = samples;
    }

    public async Task<IReadOnlyList<SampleTest>> GetQueueAsync(int analystId)
        => await _uow.SampleTests.Query()
            .Include(t => t.Sample).ThenInclude(s => s.Product)
            .Include(t => t.TestMaster)
            .Where(t => t.AnalystId == analystId &&
                        (t.Status == SampleTestStatus.Assigned ||
                         t.Status == SampleTestStatus.InProgress))
            .OrderBy(t => t.DueDate ?? DateTime.MaxValue)
            .ToListAsync();

    public async Task<SampleTest> GetForEntryAsync(int sampleTestId)
        => await _uow.SampleTests.Query()
            .Include(t => t.Sample).ThenInclude(s => s.Product)
            .Include(t => t.TestMaster)
            .Include(t => t.SpecificationLimit)
            .Include(t => t.CurrentResult)!.ThenInclude(r => r!.Versions).ThenInclude(v => v.ChangedBy)
            .Include(t => t.Reviews)
            .FirstOrDefaultAsync(t => t.Id == sampleTestId)
           ?? throw new LimsException("Sample test not found.");

    public async Task<TestResult> GetResultAsync(int testResultId)
        => await _uow.TestResults.GetByIdAsync(testResultId)
           ?? throw new LimsException("Result not found.");

    public async Task<IReadOnlyList<ResultVersion>> GetVersionsAsync(int testResultId)
        => await _uow.TestResults.GetVersionsAsync(testResultId);

    public async Task<TestResult> EnterResultAsync(int sampleTestId, ResultInput input, User user, string? ip = null)
    {
        var test = await _uow.SampleTests.Query()
            .Include(t => t.Sample)
            .Include(t => t.TestMaster)
            .Include(t => t.SpecificationLimit)
            .FirstOrDefaultAsync(t => t.Id == sampleTestId)
            ?? throw new LimsException("Sample test not found.");

        if (test.AnalystId != user.Id)
            throw new LimsException("Only the assigned analyst can enter results for this test.");
        if (test.Status is not (SampleTestStatus.Assigned or SampleTestStatus.InProgress))
            throw new LimsException($"Results cannot be entered while the test is {test.Status}.");

        ValidateInput(test.TestMaster, input);

        var outcome = _specs.Evaluate(test.SpecificationLimit, test.TestMaster,
            input.NumericValue, input.TextValue, input.PassFailValue);

        var result = new TestResult
        {
            SampleTestId = test.Id,
            NumericValue = input.NumericValue,
            TextValue = input.TextValue,
            PassFailValue = input.PassFailValue,
            Outcome = outcome,
            EnteredById = user.Id,
            EnteredAt = DateTime.UtcNow,
            Comments = input.Comments
        };
        result.Versions.Add(new ResultVersion
        {
            VersionNumber = 1,
            NumericValue = input.NumericValue,
            TextValue = input.TextValue,
            PassFailValue = input.PassFailValue,
            Outcome = outcome,
            Comments = input.Comments,
            ChangedById = user.Id,
            ChangedAt = DateTime.UtcNow
        });

        await _uow.TestResults.AddAsync(result);

        test.Status = SampleTestStatus.Completed;
        test.CompletedAt = DateTime.UtcNow;
        test.CurrentResult = result;

        // First result moves the sample into testing.
        if (test.Sample.Status == SampleStatus.Allotted)
            _samples.Transition(test.Sample, SampleStatus.InTesting, user, "Testing started", DateTime.UtcNow);

        await _uow.SaveChangesAsync();

        await RefreshSampleStageAsync(test.SampleId, user);

        if (outcome == ResultOutcome.Oos)
            await EnsureOosInvestigationAsync(test, result, user);

        return result;
    }

    public async Task CorrectResultAsync(int testResultId, ResultInput input, string reason, User user, string? ip = null)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new LimsException("A reason is mandatory for result corrections.");

        var result = await _uow.TestResults.Query()
            .Include(r => r.SampleTest).ThenInclude(t => t!.TestMaster)
            .Include(r => r.SampleTest).ThenInclude(t => t!.SpecificationLimit)
            .Include(r => r.Versions)
            .FirstOrDefaultAsync(r => r.Id == testResultId)
            ?? throw new LimsException("Result not found.");

        var test = result.SampleTest;
        if (test is null) throw new LimsException("Result is not linked to a sample test.");

        // Only the original analyst or a privileged user may correct.
        if (result.EnteredById != user.Id)
            throw new LimsException("Only the analyst who entered the result can correct it.");

        ValidateInput(test.TestMaster, input);

        var outcome = _specs.Evaluate(test.SpecificationLimit, test.TestMaster,
            input.NumericValue, input.TextValue, input.PassFailValue);

        var nextVersion = (result.Versions.Count > 0 ? result.Versions.Max(v => v.VersionNumber) : 0) + 1;
        result.Versions.Add(new ResultVersion
        {
            VersionNumber = nextVersion,
            NumericValue = input.NumericValue,
            TextValue = input.TextValue,
            PassFailValue = input.PassFailValue,
            Outcome = outcome,
            Comments = input.Comments,
            Reason = reason.Trim(),
            ChangedById = user.Id,
            ChangedAt = DateTime.UtcNow
        });

        result.NumericValue = input.NumericValue;
        result.TextValue = input.TextValue;
        result.PassFailValue = input.PassFailValue;
        result.Outcome = outcome;
        result.Comments = input.Comments;

        await _uow.SaveChangesAsync();

        if (outcome == ResultOutcome.Oos)
            await EnsureOosInvestigationAsync(test, result, user);
    }

    private static void ValidateInput(TestMaster test, ResultInput input)
    {
        switch (test.DataType)
        {
            case TestDataType.Numeric when input.NumericValue is null:
                throw new LimsException($"Test '{test.Name}' requires a numeric value.");
            case TestDataType.Text when string.IsNullOrWhiteSpace(input.TextValue):
                throw new LimsException($"Test '{test.Name}' requires a text value.");
            case TestDataType.PassFail when input.PassFailValue is null:
                throw new LimsException($"Test '{test.Name}' requires a pass/fail value.");
        }
    }

    /// <summary>
    /// When every test on the sample is completed, moves the sample to
    /// UnderReview — or OosInvestigation when any result is OOS.
    /// </summary>
    private async Task RefreshSampleStageAsync(int sampleId, User user)
    {
        var sample = await _uow.Samples.Query()
            .Include(s => s.Tests).ThenInclude(t => t.CurrentResult)
            .FirstOrDefaultAsync(s => s.Id == sampleId);
        if (sample is null) return;

        var allDone = sample.Tests.Count > 0 &&
                      sample.Tests.All(t => t.Status is SampleTestStatus.Completed or SampleTestStatus.Cancelled);
        if (!allDone || sample.Status is not (SampleStatus.InTesting or SampleStatus.Allotted))
            return;

        var hasOos = sample.Tests.Any(t => t.CurrentResult?.Outcome == ResultOutcome.Oos) ||
                     await _uow.OosInvestigations.AnyAsync(o => o.SampleId == sampleId && o.Status != OosStatus.Closed);

        var target = hasOos ? SampleStatus.OosInvestigation : SampleStatus.UnderReview;
        var reason = hasOos ? "All results submitted; OOS result(s) detected" : "All results submitted for review";
        _samples.Transition(sample, target, user, reason, DateTime.UtcNow);
        await _uow.SaveChangesAsync();
    }

    private async Task EnsureOosInvestigationAsync(SampleTest test, TestResult result, User user)
    {
        var exists = await _uow.OosInvestigations.AnyAsync(o =>
            o.TestResultId == result.Id || (o.SampleTestId == test.Id && o.Status != OosStatus.Closed));
        if (exists) return;

        var investigation = new OosInvestigation
        {
            SampleId = test.SampleId,
            SampleTestId = test.Id,
            TestResultId = result.Id,
            Status = OosStatus.Registered,
            RegisteredById = user.Id,
            RegisteredAt = DateTime.UtcNow
        };
        await _uow.OosInvestigations.AddAsync(investigation);
        await _uow.SaveChangesAsync();
    }
}
