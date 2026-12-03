namespace PharmaLIMS.Models;

/// <summary>
/// Base class for all persisted entities. Provides audit stamp fields and
/// the soft-delete flag used by the global query filters in ApplicationDbContext.
/// GxP records are never physically deleted.
/// </summary>
public abstract class EntityBase
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    /// <summary>Soft-delete flag. Entities with IsDeleted = true are hidden by global query filters.</summary>
    public bool IsDeleted { get; set; }
}
