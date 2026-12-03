using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class UsersController : LimsController
{
    private readonly IUserService _users;

    public UsersController(IUnitOfWork uow, IUserService users) : base(uow) => _users = users;

    [HttpGet, HasPermission("Users.View")]
    public async Task<IActionResult> Index()
        => View(await _users.GetAllAsync());

    [HttpGet, HasPermission("Users.Manage")]
    public async Task<IActionResult> Create()
    {
        var vm = new UserFormViewModel { Roles = (List<Role>)await _users.GetRolesAsync() };
        return View(vm);
    }

    [HttpPost, HasPermission("Users.Manage"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        model.Roles = (List<Role>)await _users.GetRolesAsync();
        if (!ModelState.IsValid) return View(model);
        if (string.IsNullOrWhiteSpace(model.Password) || model.Password.Length < 8)
        {
            ModelState.AddModelError(nameof(model.Password), "Password is required (min 8 characters).");
            return View(model);
        }

        try
        {
            SetAuditReason("User created");
            var role = await _users.GetRoleAsync(model.RoleId)
                ?? throw new LimsException("Role not found.");
            await _users.CreateUserAsync(new User
            {
                Email = model.Email.Trim(),
                FullName = model.FullName.Trim(),
                RoleId = model.RoleId,
                Role = role,
                IsActive = model.IsActive
            }, model.Password);
            TempData["Success"] = "User created.";
            return RedirectToAction(nameof(Index));
        }
        catch (LimsException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet, HasPermission("Users.Manage")]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _users.GetByIdAsync(id);
        if (user is null) return NotFound();
        return View(new UserFormViewModel
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            RoleId = user.RoleId,
            IsActive = user.IsActive,
            Roles = (List<Role>)await _users.GetRolesAsync()
        });
    }

    [HttpPost, HasPermission("Users.Manage"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserFormViewModel model)
    {
        model.Roles = (List<Role>)await _users.GetRolesAsync();
        if (!ModelState.IsValid) return View(model);

        try
        {
            var user = await _users.GetByIdAsync(id)
                ?? throw new LimsException("User not found.");
            user.FullName = model.FullName.Trim();
            user.Email = model.Email.Trim();
            user.RoleId = model.RoleId;
            user.IsActive = model.IsActive;

            SetAuditReason("User updated");
            await _users.UpdateUserAsync(user);

            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                if (model.Password.Length < 8)
                    throw new LimsException("Password must be at least 8 characters.");
                await _users.ResetPasswordAsync(id, model.Password);
            }

            TempData["Success"] = "User updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (LimsException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpPost, HasPermission("Users.Manage"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, bool isActive)
    {
        try
        {
            SetAuditReason(isActive ? "User activated" : "User deactivated");
            await _users.SetActiveAsync(id, isActive);
            TempData["Success"] = isActive ? "User activated." : "User deactivated.";
        }
        catch (LimsException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}
