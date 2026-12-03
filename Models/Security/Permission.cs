namespace PharmaLIMS.Models;

/// <summary>A granular permission code such as "Samples.Accept" or "Results.Enter".</summary>
public class Permission
{
    public int Id { get; set; }

    /// <summary>Stable permission code used by authorization checks.</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Owning module name, e.g. "Samples", "Results".</summary>
    public string? Module { get; set; }

    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
