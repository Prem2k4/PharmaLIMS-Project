using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class AllotmentService : IAllotmentService
{
    private readonly IUnitOfWork _uow;

    public AllotmentService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<User>> GetAnalystsAsync()
        => await _uow.Users.Query()
            .Include(u => u.Role)
            .Where(u => u.IsActive && u.Role.Name == "Analyst")
            .OrderBy(u => u.FullName)
            .ToListAsync();

    public async Task<IReadOnlyList<AnalystWorkloadItem>> GetWorkloadAsync()
    {
        var analysts = await GetAnalystsAsync();
        var items = analysts.Select(a => new AnalystWorkloadItem
        {
            AnalystId = a.Id,
            AnalystName = a.FullName
        }).ToList();

        var counts = await _uow.SampleTests.Query()
            .Where(t => t.AnalystId != null &&
                        t.Status != SampleTestStatus.Cancelled &&
                        t.Status != SampleTestStatus.Completed)
            .GroupBy(t => t.AnalystId!.Value)
            .Select(g => new
            {
                AnalystId = g.Key,
                Pending = g.Count(t => t.Status == SampleTestStatus.Pending),
                Assigned = g.Count(t => t.Status == SampleTestStatus.Assigned),
                InProgress = g.Count(t => t.Status == SampleTestStatus.InProgress)
            })
            .ToListAsync();

        var completed = await _uow.SampleTests.Query()
            .Where(t => t.AnalystId != null && t.Status == SampleTestStatus.Completed)
            .GroupBy(t => t.AnalystId!.Value)
            .Select(g => new { AnalystId = g.Key, Count = g.Count() })
            .ToListAsync();

        foreach (var item in items)
        {
            var c = counts.FirstOrDefault(x => x.AnalystId == item.AnalystId);
            item.PendingCount = c?.Pending ?? 0;
            item.AssignedCount = c?.Assigned ?? 0;
            item.InProgressCount = c?.InProgress ?? 0;
            item.CompletedCount = completed.FirstOrDefault(x => x.AnalystId == item.AnalystId)?.Count ?? 0;
        }

        return items.OrderByDescending(i => i.TotalOpen).ToList();
    }

    public async Task<IReadOnlyList<SampleTest>> GetPendingTestsAsync(int? analystId = null)
    {
        var q = _uow.SampleTests.Query()
            .Include(t => t.Sample).ThenInclude(s => s.Product)
            .Include(t => t.TestMaster)
            .Include(t => t.Analyst)
            .Where(t => t.Status == SampleTestStatus.Pending ||
                        t.Status == SampleTestStatus.Assigned ||
                        t.Status == SampleTestStatus.InProgress);

        if (analystId.HasValue)
            q = q.Where(t => t.AnalystId == analystId.Value);

        return await q.OrderBy(t => t.DueDate ?? DateTime.MaxValue).ToListAsync();
    }

    public async Task AssignAsync(int sampleTestId, int analystId, User user, string? ip = null)
    {
        var test = await _uow.SampleTests.Query()
            .Include(t => t.Sample)
            .FirstOrDefaultAsync(t => t.Id == sampleTestId)
            ?? throw new LimsException("Sample test not found.");

        if (test.Status is SampleTestStatus.Completed or SampleTestStatus.Cancelled)
            throw new LimsException("Cannot allot a completed or cancelled test.");

        var analyst = await _uow.Users.Query()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == analystId)
            ?? throw new LimsException("Analyst not found.");

        if (!analyst.IsActive)
            throw new LimsException($"User '{analyst.FullName}' is inactive.");
        if (analyst.Role.Name != "Analyst")
            throw new LimsException($"User '{analyst.FullName}' does not hold the Analyst role.");

        test.AnalystId = analystId;
        test.AssignedAt = DateTime.UtcNow;
        test.Status = SampleTestStatus.Assigned;

        // First allotment lifts the sample into testing when every test has an analyst.
        if (test.Sample.Status == SampleStatus.Allotted &&
            !await _uow.SampleTests.AnyAsync(t => t.SampleId == test.SampleId &&
                                                t.Status == SampleTestStatus.Pending && t.Id != test.Id))
        {
            // remains Allotted until results start; status moves to InTesting on first result
        }

        await _uow.SaveChangesAsync();
    }
}
