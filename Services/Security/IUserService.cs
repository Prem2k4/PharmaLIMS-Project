using PharmaLIMS.Models;
using PharmaLIMS.Repositories;

namespace PharmaLIMS.Services;

public record LoginResult(User? User, string? Error);

/// <summary>User authentication, lockout policy, profile and administration.</summary>
public interface IUserService
{
    /// <summary>Validates credentials, applies the 5-attempt lockout policy, stamps last login.</summary>
    Task<LoginResult> ValidateCredentialsAsync(string email, string password);

    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetWithRoleAsync(int id);
    Task<IReadOnlyList<User>> GetAllAsync(bool includeInactive = true);

    Task<User> CreateUserAsync(User user, string password);
    Task UpdateUserAsync(User user);
    Task SetActiveAsync(int userId, bool isActive);
    Task ResetPasswordAsync(int userId, string newPassword);
    Task ChangeOwnPasswordAsync(int userId, string currentPassword, string newPassword);
    Task UpdateProfileAsync(int userId, string fullName, string? email);

    // Roles & permissions
    Task<IReadOnlyList<Role>> GetRolesAsync();
    Task<Role?> GetRoleAsync(int id);
    Task<Role> CreateRoleAsync(string name, string? description);
    Task UpdateRoleAsync(Role role);
    Task UpdateRolePermissionsAsync(int roleId, IEnumerable<int> permissionIds);
    Task<IReadOnlyList<Permission>> GetPermissionsAsync();
    Task<IReadOnlyList<string>> GetPermissionCodesAsync(int userId);
    Task<bool> HasPermissionAsync(int userId, string permissionCode);
}
