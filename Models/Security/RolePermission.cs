namespace PharmaLIMS.Models;

/// <summary>Join entity mapping a role to a permission.</summary>
public class RolePermission
{
    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;

    public int PermissionId { get; set; }
    public Permission Permission { get; set; } = null!;
}
