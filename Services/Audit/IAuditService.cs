using PharmaLIMS.Models;

namespace PharmaLIMS.Services;

public class AuditSearchCriteria
{
    public string? UserName { get; set; }
    public string? EntityName { get; set; }
    public int? RecordId { get; set; }
    public string? Action { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

/// <summary>Read-only access to the append-only audit trail (21 CFR Part 11).</summary>
public interface IAuditService
{
    Task<(IReadOnlyList<AuditTrail> Items, int Total)> SearchAsync(AuditSearchCriteria criteria);
    Task<IReadOnlyList<string>> GetEntityNamesAsync();
    Task<IReadOnlyList<string>> GetUserNamesAsync();

    /// <summary>Appends a manual audit entry (logins, signatures, exports).</summary>
    Task LogAsync(string action, string entityName, int? recordId, string? reason,
        string? userName, int? userId, string? ip);

    /// <summary>Renders the current filter as CSV (includes header row).</summary>
    Task<string> ExportCsvAsync(AuditSearchCriteria criteria);
}
