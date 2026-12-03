using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _uow;

    public DashboardService(IUnitOfWork uow) => _uow = uow;

    public async Task<DashboardKpis> GetKpisAsync()
    {
        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);

        return new DashboardKpis
        {
            ReceivedToday = await _uow.Samples.CountAsync(s => s.ReceivedDate >= today && s.ReceivedDate < tomorrow),
            InTesting = await _uow.Samples.CountAsync(s => s.Status == SampleStatus.InTesting),
            UnderReview = await _uow.Samples.CountAsync(s => s.Status == SampleStatus.UnderReview),
            Overdue = await _uow.Samples.CountAsync(s =>
                s.DueDate < DateTime.UtcNow &&
                s.Status != SampleStatus.Approved &&
                s.Status != SampleStatus.Rejected &&
                s.Status != SampleStatus.Reported),
            OpenOos = await _uow.OosInvestigations.CountAsync(o => o.Status != OosStatus.Closed)
        };
    }

    public async Task<IReadOnlyList<StatusCount>> GetSamplesByStatusAsync()
        => await _uow.Samples.Query()
            .GroupBy(s => s.Status)
            .Select(g => new StatusCount { Status = g.Key.ToString(), Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

    public async Task<IReadOnlyList<ProductTypeCount>> GetSamplesByProductTypeAsync()
        => await _uow.Samples.Query()
            .Include(s => s.Product)
            .GroupBy(s => s.Product.ProductType)
            .Select(g => new ProductTypeCount { ProductType = g.Key.ToString(), Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

    public async Task<IReadOnlyList<Sample>> GetUrgentSamplesAsync(int take = 10)
        => await _uow.Samples.Query()
            .Include(s => s.Product)
            .Where(s => s.Priority != SamplePriority.Routine &&
                        s.Status != SampleStatus.Approved &&
                        s.Status != SampleStatus.Rejected &&
                        s.Status != SampleStatus.Reported)
            .OrderBy(s => s.DueDate ?? DateTime.MaxValue)
            .Take(take)
            .ToListAsync();
}
