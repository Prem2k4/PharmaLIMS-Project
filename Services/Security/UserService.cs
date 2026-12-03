using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Security;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class UserService : IUserService
{
    private readonly IUnitOfWork _uow;

    public UserService(IUnitOfWork uow) => _uow = uow;

    public async Task<LoginResult> ValidateCredentialsAsync(string email, string password)
    {
        var user = await _uow.Users.Query()
            .Include(u => u.Role)
            .ThenInclude(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Email == email);

        if (user is null || !user.IsActive)
            return new LoginResult(null, "Invalid email or password.");

        if (user.IsLockedOut)
            return new LoginResult(null, $"Account locked until {user.LockoutEnd:HH:mm} UTC. Try again later.");

        if (!PasswordHasher.Verify(password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= PasswordHasher.MaxFailedAttempts)
            {
                user.LockoutEnd = DateTime.UtcNow.Add(PasswordHasher.LockoutDuration);
                user.FailedLoginAttempts = 0;
                await _uow.SaveChangesAsync();
                return new LoginResult(null, "Too many failed attempts. Account locked for 15 minutes.");
            }
            await _uow.SaveChangesAsync();
            return new LoginResult(null, $"Invalid email or password. {PasswordHasher.MaxFailedAttempts - user.FailedLoginAttempts} attempt(s) remaining.");
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastLoginAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync();
        return new LoginResult(user, null);
    }

    public Task<User?> GetByEmailAsync(string email)
        => _uow.Users.Query().FirstOrDefaultAsync(u => u.Email == email);

    public Task<User?> GetByIdAsync(int id)
        => _uow.Users.GetByIdAsync(id);

    public async Task<User?> GetWithRoleAsync(int id)
        => await _uow.Users.Query()
            .Include(u => u.Role)
            .ThenInclude(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Id == id);

    public async Task<IReadOnlyList<User>> GetAllAsync(bool includeInactive = true)
        => await _uow.Users.Query()
            .Include(u => u.Role)
            .Where(u => includeInactive || u.IsActive)
            .OrderBy(u => u.FullName)
            .ToListAsync();

    public async Task<User> CreateUserAsync(User user, string password)
    {
        if (await _uow.Users.AnyAsync(u => u.Email == user.Email))
            throw new LimsException($"A user with email '{user.Email}' already exists.");
        user.PasswordHash = PasswordHasher.Hash(password);
        await _uow.Users.AddAsync(user);
        await _uow.SaveChangesAsync();
        return user;
    }

    public async Task UpdateUserAsync(User user)
    {
        _uow.Users.Update(user);
        await _uow.SaveChangesAsync();
    }

    public async Task SetActiveAsync(int userId, bool isActive)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new LimsException("User not found.");
        user.IsActive = isActive;
        if (!isActive)
        {
            user.LockoutEnd = null;
            user.FailedLoginAttempts = 0;
        }
        await _uow.SaveChangesAsync();
    }

    public async Task ResetPasswordAsync(int userId, string newPassword)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new LimsException("User not found.");
        user.PasswordHash = PasswordHasher.Hash(newPassword);
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        await _uow.SaveChangesAsync();
    }

    public async Task ChangeOwnPasswordAsync(int userId, string currentPassword, string newPassword)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new LimsException("User not found.");
        if (!PasswordHasher.Verify(currentPassword, user.PasswordHash))
            throw new LimsException("Current password is incorrect.");
        user.PasswordHash = PasswordHasher.Hash(newPassword);
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        await _uow.SaveChangesAsync();
    }

    public async Task UpdateProfileAsync(int userId, string fullName, string? email)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new LimsException("User not found.");
        user.FullName = fullName;
        if (!string.IsNullOrWhiteSpace(email) && email != user.Email)
        {
            if (await _uow.Users.AnyAsync(u => u.Email == email && u.Id != userId))
                throw new LimsException("Email is already in use.");
            user.Email = email;
        }
        await _uow.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<Role>> GetRolesAsync()
        => await _uow.Roles.Query()
            .Include(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .OrderBy(r => r.Name)
            .ToListAsync();

    public async Task<Role?> GetRoleAsync(int id)
        => await _uow.Roles.Query()
            .Include(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Id == id);

    public async Task<Role> CreateRoleAsync(string name, string? description)
    {
        if (await _uow.Roles.AnyAsync(r => r.Name == name))
            throw new LimsException($"Role '{name}' already exists.");
        var role = new Role { Name = name, Description = description, IsSystem = false };
        await _uow.Roles.AddAsync(role);
        await _uow.SaveChangesAsync();
        return role;
    }

    public async Task UpdateRoleAsync(Role role)
    {
        if (role.IsSystem && role.Name != (await _uow.Roles.GetByIdAsync(role.Id))?.Name)
            throw new LimsException("System role names cannot be changed.");
        _uow.Roles.Update(role);
        await _uow.SaveChangesAsync();
    }

    public async Task UpdateRolePermissionsAsync(int roleId, IEnumerable<int> permissionIds)
    {
        var role = await _uow.Roles.Query()
            .Include(r => r.RolePermissions)
            .FirstOrDefaultAsync(r => r.Id == roleId)
            ?? throw new LimsException("Role not found.");

        var wanted = permissionIds.ToHashSet();
        foreach (var existing in role.RolePermissions.Where(rp => !wanted.Contains(rp.PermissionId)).ToList())
            _uow.RolePermissions.Remove(existing);
        foreach (var id in wanted.Except(role.RolePermissions.Select(rp => rp.PermissionId)))
            role.RolePermissions.Add(new RolePermission { RoleId = roleId, PermissionId = id });

        await _uow.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<Permission>> GetPermissionsAsync()
        => await _uow.Permissions.Query().OrderBy(p => p.Module).ThenBy(p => p.Code).ToListAsync();

    public async Task<IReadOnlyList<string>> GetPermissionCodesAsync(int userId)
    {
        var user = await _uow.Users.Query()
            .Where(u => u.Id == userId)
            .Select(u => new { u.RoleId })
            .FirstOrDefaultAsync();
        if (user is null) return Array.Empty<string>();

        return await _uow.RolePermissions.Query()
            .Where(rp => rp.RoleId == user.RoleId)
            .Select(rp => rp.Permission.Code)
            .ToListAsync();
    }

    public async Task<bool> HasPermissionAsync(int userId, string permissionCode)
    {
        var user = await _uow.Users.Query()
            .Where(u => u.Id == userId && u.IsActive)
            .Select(u => new { u.RoleId })
            .FirstOrDefaultAsync();
        if (user is null) return false;

        return await _uow.RolePermissions.Query()
            .AnyAsync(rp => rp.RoleId == user.RoleId && rp.Permission.Code == permissionCode);
    }
}
