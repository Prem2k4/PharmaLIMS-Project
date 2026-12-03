namespace PharmaLIMS.Models;

/// <summary>
/// 21 CFR Part 11 style audit record. Append-only: rows are written by the
/// DbContext SaveChanges pipeline and are never updated or deleted.
/// </summary>
public class AuditTrail
{
    public int Id { get; set; }

    /// <summary>UTC timestamp of the change.</summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>Id of the acting user; null for system actions.</summary>
    public int? UserId { get; set; }
    public string? UserName { get; set; }

    /// <summary>Action performed, e.g. Create / Update / Delete / Login / Signature.</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>CLR type name of the audited entity.</summary>
    public string EntityName { get; set; } = string.Empty;

    /// <summary>Primary key of the audited record.</summary>
    public int? RecordId { get; set; }

    /// <summary>JSON snapshot of changed properties before the change.</summary>
    public string? OldValue { get; set; }

    /// <summary>JSON snapshot of changed properties after the change.</summary>
    public string? NewValue { get; set; }

    /// <summary>Mandatory reason supplied by the user for GxP record changes.</summary>
    public string? Reason { get; set; }

    /// <summary>Client IP address of the request.</summary>
    public string? IpAddress { get; set; }
}
