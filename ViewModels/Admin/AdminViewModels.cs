using System.ComponentModel.DataAnnotations;
using PharmaLIMS.Models;

namespace PharmaLIMS.ViewModels;

public class UserFormViewModel
{
    public int Id { get; set; }

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string FullName { get; set; } = string.Empty;

    [Required, Display(Name = "Role")]
    public int RoleId { get; set; }

    [StringLength(100), Display(Name = "Password (leave blank to keep)")]
    public string? Password { get; set; }

    public bool IsActive { get; set; } = true;

    public List<Role> Roles { get; set; } = new();
}

public class RoleEditViewModel
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public bool IsSystem { get; set; }

    /// <summary>Ids of permissions granted to this role.</summary>
    public List<int> PermissionIds { get; set; } = new();

    public List<Role> Roles { get; set; } = new();
    public List<Permission> Permissions { get; set; } = new();
    public List<int> CurrentPermissionIds { get; set; } = new();
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password), Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password), Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
