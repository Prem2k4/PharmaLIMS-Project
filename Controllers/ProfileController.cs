using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class ProfileController : LimsController
{
    private readonly IUserService _users;

    public ProfileController(IUnitOfWork uow, IUserService users) : base(uow) => _users = users;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await CurrentUserAsync();
        ViewBag.User = user;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(string fullName, string? email)
    {
        try
        {
            var user = await CurrentUserAsync();
            SetAuditReason("Profile updated");
            await _users.UpdateProfileAsync(user.Id, fullName, email);
            TempData["Success"] = "Profile updated.";
        }
        catch (LimsException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (model.NewPassword != model.ConfirmPassword)
            ModelState.AddModelError(nameof(model.ConfirmPassword), "Passwords do not match.");
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please correct the password form.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var user = await CurrentUserAsync();
            SetAuditReason("Password changed");
            await _users.ChangeOwnPasswordAsync(user.Id, model.CurrentPassword, model.NewPassword);
            TempData["Success"] = "Password changed.";
        }
        catch (LimsException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}
