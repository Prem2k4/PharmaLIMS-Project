using System.Text;
using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class AuditService : IAuditService
{
    private readonly IUnitOfWork _uow;

    public AuditService(IUnitOfWork uow) => _uow = uow;

    private IQueryable<AuditTrail> BuildQuery(AuditSearchCriteria c)
    {
        var q = _uow.AuditTrails.Query().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(c.UserName))
            q = q.Where(a => a.UserName != null && a.UserName.Contains(c.UserName));
        if (!string.IsNullOrWhiteSpace(c.EntityName))
            q = q.Where(a => a.EntityName == c.EntityName);
        if (c.RecordId.HasValue)
            q = q.Where(a => a.RecordId == c.RecordId.Value);
        if (!string.IsNullOrWhiteSpace(c.Action))
            q = q.Where(a => a.Action == c.Action);
        if (c.From.HasValue)
            q = q.Where(a => a.Timestamp >= c.From.Value);
        if (c.To.HasValue)
            q = q.Where(a => a.Timestamp <= c.To.Value.Date.AddDays(1));

        return q;
    }

    public async Task<(IReadOnlyList<AuditTrail> Items, int Total)> SearchAsync(AuditSearchCriteria criteria)
    {
        var q = BuildQuery(criteria);
        var total = await q.CountAsync();
        var items = await q
            .OrderByDescending(a => a.Timestamp)
            .ThenByDescending(a => a.Id)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<string>> GetEntityNamesAsync()
        => await _uow.AuditTrails.Query()
            .Select(a => a.EntityName).Distinct().OrderBy(e => e).ToListAsync();

    public async Task<IReadOnlyList<string>> GetUserNamesAsync()
        => await _uow.AuditTrails.Query()
            .Where(a => a.UserName != null)
            .Select(a => a.UserName!).Distinct().OrderBy(u => u).ToListAsync();

    public async Task LogAsync(string action, string entityName, int? recordId, string? reason,
        string? userName, int? userId, string? ip)
    {
        await _uow.AuditTrails.AddAsync(new AuditTrail
        {
            Timestamp = DateTime.UtcNow,
            Action = action,
            EntityName = entityName,
            RecordId = recordId,
            Reason = reason,
            UserName = userName,
            UserId = userId,
            IpAddress = ip
        });
        await _uow.SaveChangesAsync();
    }

    public async Task<string> ExportCsvAsync(AuditSearchCriteria criteria)
    {
        var rows = await BuildQuery(criteria)
            .OrderByDescending(a => a.Timestamp)
            .Take(50_000)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Timestamp,User,Action,Entity,RecordId,Reason,IP,OldValue,NewValue");
        foreach (var a in rows)
            sb.AppendLine(string.Join(",",
                Csv(a.Timestamp.ToString("o")),
                Csv(a.UserName),
                Csv(a.Action),
                Csv(a.EntityName),
                a.RecordId?.ToString() ?? "",
                Csv(a.Reason),
                Csv(a.IpAddress),
                Csv(a.OldValue),
                Csv(a.NewValue)));
        return sb.ToString();
    }

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "\"\"";
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
