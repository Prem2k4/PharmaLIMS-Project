using System.Text;
using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class ReportService : IReportService
{
    private readonly IUnitOfWork _uow;
    private readonly IAllotmentService _allotment;

    public ReportService(IUnitOfWork uow, IAllotmentService allotment)
    {
        _uow = uow;
        _allotment = allotment;
    }

    public async Task<IReadOnlyList<Sample>> SampleStatusReportAsync(DateTime? from, DateTime? to,
        int? productId, SampleStatus? status)
    {
        var q = _uow.Samples.Query()
            .Include(s => s.Product)
            .Include(s => s.ReceivedBy)
            .AsNoTracking();

        if (from.HasValue) q = q.Where(s => s.ReceivedDate >= from.Value);
        if (to.HasValue) q = q.Where(s => s.ReceivedDate <= to.Value.Date.AddDays(1));
        if (productId.HasValue) q = q.Where(s => s.ProductId == productId.Value);
        if (status.HasValue) q = q.Where(s => s.Status == status.Value);

        return await q.OrderByDescending(s => s.ReceivedDate).ToListAsync();
    }

    public async Task<IReadOnlyList<TurnaroundRow>> TurnaroundReportAsync(DateTime? from, DateTime? to)
    {
        var samples = await _uow.Samples.Query()
            .Include(s => s.Product)
            .Include(s => s.Approvals)
            .Where(s => s.Status == SampleStatus.Approved || s.Status == SampleStatus.Reported)
            .AsNoTracking()
            .ToListAsync();

        var rows = samples.Select(s =>
        {
            var approvedAt = s.Approvals
                .Where(a => a.Decision == ApprovalDecision.Approved)
                .Select(a => (DateTime?)a.DecidedAt)
                .Max();
            return new TurnaroundRow
            {
                SampleNumber = s.SampleNumber,
                ProductName = s.Product.Name,
                BatchNumber = s.BatchNumber,
                ReceivedDate = s.ReceivedDate,
                CompletedDate = approvedAt,
                TurnaroundDays = approvedAt.HasValue
                    ? Math.Round((approvedAt.Value - s.ReceivedDate).TotalDays, 1) : null,
                Status = s.Status.ToString()
            };
        }).AsEnumerable();

        if (from.HasValue) rows = rows.Where(r => r.ReceivedDate >= from.Value);
        if (to.HasValue) rows = rows.Where(r => r.ReceivedDate <= to.Value.Date.AddDays(1));

        return rows.OrderByDescending(r => r.ReceivedDate).ToList();
    }

    public Task<IReadOnlyList<AnalystWorkloadItem>> AnalystWorkloadReportAsync()
        => _allotment.GetWorkloadAsync();

    public async Task<IReadOnlyList<OosInvestigation>> OosReportAsync(DateTime? from, DateTime? to)
    {
        var q = _uow.OosInvestigations.Query()
            .Include(o => o.Sample).ThenInclude(s => s.Product)
            .Include(o => o.SampleTest).ThenInclude(t => t!.TestMaster)
            .AsNoTracking();

        if (from.HasValue) q = q.Where(o => o.RegisteredAt >= from.Value);
        if (to.HasValue) q = q.Where(o => o.RegisteredAt <= to.Value.Date.AddDays(1));

        return await q.OrderByDescending(o => o.RegisteredAt).ToListAsync();
    }

    public async Task<string> ExportCsvAsync(string report, DateTime? from, DateTime? to,
        int? productId, SampleStatus? status)
    {
        var sb = new StringBuilder();

        switch (report)
        {
            case "sample-status":
            {
                var rows = await SampleStatusReportAsync(from, to, productId, status);
                sb.AppendLine("SampleNumber,Product,BatchNumber,Supplier,SampleType,Quantity,Unit,ReceivedDate,Priority,Status");
                foreach (var s in rows)
                    sb.AppendLine(string.Join(",",
                        s.SampleNumber, Csv(s.Product.Name), s.BatchNumber, Csv(s.Supplier),
                        s.SampleType, s.Quantity, s.Unit ?? "",
                        s.ReceivedDate.ToString("yyyy-MM-dd"), s.Priority, s.Status));
                break;
            }
            case "turnaround":
            {
                var rows = await TurnaroundReportAsync(from, to);
                sb.AppendLine("SampleNumber,Product,BatchNumber,ReceivedDate,ApprovedDate,TurnaroundDays,Status");
                foreach (var r in rows)
                    sb.AppendLine(string.Join(",", r.SampleNumber, Csv(r.ProductName), r.BatchNumber,
                        r.ReceivedDate.ToString("yyyy-MM-dd"),
                        r.CompletedDate?.ToString("yyyy-MM-dd") ?? "",
                        r.TurnaroundDays?.ToString() ?? "", r.Status));
                break;
            }
            case "workload":
            {
                var rows = await AnalystWorkloadReportAsync();
                sb.AppendLine("Analyst,Pending,Assigned,InProgress,Completed,TotalOpen");
                foreach (var r in rows)
                    sb.AppendLine($"{Csv(r.AnalystName)},{r.PendingCount},{r.AssignedCount},{r.InProgressCount},{r.CompletedCount},{r.TotalOpen}");
                break;
            }
            case "oos":
            {
                var rows = await OosReportAsync(from, to);
                sb.AppendLine("OosId,SampleNumber,Product,Batch,Test,Status,QualityDecision,RegisteredAt,QaApprovedAt");
                foreach (var o in rows)
                    sb.AppendLine(string.Join(",",
                        o.Id, o.Sample.SampleNumber, Csv(o.Sample.Product.Name), o.Sample.BatchNumber,
                        Csv(o.SampleTest?.TestMaster.Name), o.Status, o.QualityDecision,
                        o.RegisteredAt.ToString("yyyy-MM-dd"),
                        o.QaApprovedAt?.ToString("yyyy-MM-dd") ?? ""));
                break;
            }
            default:
                throw new LimsException("Unknown report type.");
        }

        return sb.ToString();
    }

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "\"\"";
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
