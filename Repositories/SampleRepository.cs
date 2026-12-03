using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Data;
using PharmaLIMS.Models;

namespace PharmaLIMS.Repositories;

/// <inheritdoc />
public class SampleRepository : Repository<Sample>, ISampleRepository
{
    public SampleRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Sample?> GetWithDetailsAsync(int id, CancellationToken ct = default)
        => await Context.Samples
            .Include(s => s.Product)
            .Include(s => s.ReceivedBy).ThenInclude(u => u.Role)
            .Include(s => s.StatusHistory).ThenInclude(h => h.ChangedBy)
            .Include(s => s.Tests).ThenInclude(t => t.TestMaster)
            .Include(s => s.Tests).ThenInclude(t => t.Analyst)
            .Include(s => s.Tests).ThenInclude(t => t.CurrentResult)
            .Include(s => s.OosInvestigations)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<Sample?> GetBySampleNumberAsync(string sampleNumber, CancellationToken ct = default)
        => await Context.Samples
            .Include(s => s.Product)
            .Include(s => s.StatusHistory)
            .FirstOrDefaultAsync(s => s.SampleNumber == sampleNumber, ct);

    public async Task<(IReadOnlyList<Sample> Items, int TotalCount)> SearchAsync(
        SampleSearchCriteria criteria, CancellationToken ct = default)
    {
        var query = Context.Samples
            .Include(s => s.Product)
            .Include(s => s.ReceivedBy)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(criteria.SampleNumber))
            query = query.Where(s => s.SampleNumber.Contains(criteria.SampleNumber));
        if (!string.IsNullOrWhiteSpace(criteria.BatchNumber))
            query = query.Where(s => s.BatchNumber.Contains(criteria.BatchNumber));
        if (criteria.ProductId.HasValue)
            query = query.Where(s => s.ProductId == criteria.ProductId.Value);
        if (criteria.Status.HasValue)
            query = query.Where(s => s.Status == criteria.Status.Value);
        if (criteria.Priority.HasValue)
            query = query.Where(s => s.Priority == criteria.Priority.Value);
        if (criteria.SampleType.HasValue)
            query = query.Where(s => s.SampleType == criteria.SampleType.Value);
        if (criteria.ReceivedFrom.HasValue)
            query = query.Where(s => s.ReceivedDate >= criteria.ReceivedFrom.Value);
        if (criteria.ReceivedTo.HasValue)
            query = query.Where(s => s.ReceivedDate <= criteria.ReceivedTo.Value);

        var total = await query.CountAsync(ct);

        query = criteria.SortBy?.ToLowerInvariant() switch
        {
            "samplenumber" => criteria.SortDescending
                ? query.OrderByDescending(s => s.SampleNumber)
                : query.OrderBy(s => s.SampleNumber),
            "batchnumber" => criteria.SortDescending
                ? query.OrderByDescending(s => s.BatchNumber)
                : query.OrderBy(s => s.BatchNumber),
            "duedate" => criteria.SortDescending
                ? query.OrderByDescending(s => s.DueDate)
                : query.OrderBy(s => s.DueDate),
            "priority" => criteria.SortDescending
                ? query.OrderByDescending(s => s.Priority)
                : query.OrderBy(s => s.Priority),
            _ => criteria.SortDescending
                ? query.OrderByDescending(s => s.ReceivedDate)
                : query.OrderBy(s => s.ReceivedDate)
        };

        var items = await query
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<string> GetNextSampleNumberAsync(int year, CancellationToken ct = default)
    {
        var prefix = $"SMP-{year}-";
        var last = await Context.Samples
            .Where(s => s.SampleNumber.StartsWith(prefix))
            .OrderByDescending(s => s.SampleNumber)
            .Select(s => s.SampleNumber)
            .FirstOrDefaultAsync(ct);

        var next = 1;
        if (last is not null &&
            int.TryParse(last.AsSpan(prefix.Length), out var parsed))
            next = parsed + 1;

        return $"{prefix}{next:D6}";
    }
}
