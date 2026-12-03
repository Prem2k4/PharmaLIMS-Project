namespace PharmaLIMS.Models;

/// <summary>LIMS application user with lockout and failed-login tracking.</summary>
public class User : EntityBase
{
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;

    /// <summary>PBKDF2 hash produced by Security.PasswordHasher.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    /// <summary>Consecutive failed login attempts; reset on success.</summary>
    public int FailedLoginAttempts { get; set; }

    /// <summary>Account is locked until this UTC time (null = not locked).</summary>
    public DateTime? LockoutEnd { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;

    public ICollection<ElectronicSignature> Signatures { get; set; } = new List<ElectronicSignature>();

    public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd.Value > DateTime.UtcNow;
}
