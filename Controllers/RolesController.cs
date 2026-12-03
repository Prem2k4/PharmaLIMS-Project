using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class RolesController : LimsController
{
    private readonly IUserService _users;

    public RolesController(IUnitOfWork uow, IUserService users) : base(uow) => _users = users;

    [HttpGet, HasPermission("Roles.View")]
    public async Task<IActionResult> Index()
        => View(await _users.GetRolesAsync());

    [HttpGet, HasPermission("Roles.Manage")]
    public async Task<IActionResult> Edit(int id)
    {
        var role = await _users.GetRoleAsync(id);
        if (role is null) return NotFound();

        var permissions = await _users.GetPermissionsAsync();
        var vm = new RoleEditViewModel
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            IsSystem = role.IsSystem,
            CurrentPermissionIds = role.RolePermissions.Select(rp => rp.PermissionId).ToList(),
            Permissions = permissions.ToList(),
            Roles = (List<Role>)await _users.GetRolesAsync()
        };
        return View(vm);
    }

    [HttpPost, HasPermission("Roles.Manage"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(RoleEditViewModel model)
    {
        try
        {
            var role = await _users.GetRoleAsync(model.Id)
                ?? throw new LimsException("Role not found.");

            if (!role.IsSystem)
            {
                role.Name = model.Name.Trim();
                role.Description = model.Description;
                SetAuditReason("Role updated");
                await _users.UpdateRoleAsync(role);
            }

            SetAuditReason($"Role '{role.Name}' permissions updated");
            await _users.UpdateRolePermissionsAsync(model.Id, model.PermissionIds);
            TempData["Success"] = "Role saved.";
            return RedirectToAction(nameof(Index));
        }
        catch (LimsException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            model.Permissions = (await _users.GetPermissionsAsync()).ToList();
            return View(model);
        }
    }

    [HttpGet, HasPermission("Roles.Manage")]
    public async Task<IActionResult> Create()
        => View(new RoleEditViewModel
        {
            Permissions = (await _users.GetPermissionsAsync()).ToList()
        });

    [HttpPost, HasPermission("Roles.Manage"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoleEditViewModel model)
    {
        try
        {
            SetAuditReason($"Role '{model.Name}' created");
            var role = await _users.CreateRoleAsync(model.Name.Trim(), model.Description);
            await _users.UpdateRolePermissionsAsync(role.Id, model.PermissionIds);
            TempData["Success"] = "Role created.";
            return RedirectToAction(nameof(Index));
        }
        catch (LimsException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            model.Permissions = (await _users.GetPermissionsAsync()).ToList();
            return View(model);
        }
    }
}
