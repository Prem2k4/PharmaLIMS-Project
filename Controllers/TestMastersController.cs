using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class TestMastersController : LimsController
{
    private readonly ITestMasterService _tests;

    public TestMastersController(IUnitOfWork uow, ITestMasterService tests) : base(uow)
        => _tests = tests;

    [HttpGet]
    public async Task<IActionResult> Index(string? search, bool activeOnly = false)
        => View(await _tests.GetAllAsync(activeOnly, search));

    [HttpGet, HasPermission("Tests.Create")]
    public IActionResult Create() => View("Form", new TestMasterFormViewModel());

    [HttpPost, HasPermission("Tests.Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TestMasterFormViewModel model)
    {
        if (!ModelState.IsValid) return View("Form", model);
        try
        {
            SetAuditReason("Test master created");
            await _tests.CreateAsync(ToEntity(model));
            TempData["Success"] = "Test master created.";
            return RedirectToAction(nameof(Index));
        }
        catch (LimsException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Form", model);
        }
    }

    [HttpGet, HasPermission("Tests.Edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var test = await _tests.GetByIdAsync(id);
        if (test is null) return NotFound();
        return View("Form", new TestMasterFormViewModel
        {
            Id = test.Id, Code = test.Code, Name = test.Name, StpReference = test.StpReference,
            Unit = test.Unit, DataType = test.DataType, IsActive = test.IsActive
        });
    }

    [HttpPost, HasPermission("Tests.Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TestMasterFormViewModel model)
    {
        if (!ModelState.IsValid) return View("Form", model);
        try
        {
            SetAuditReason("Test master updated");
            var entity = ToEntity(model);
            entity.Id = id;
            await _tests.UpdateAsync(entity);
            TempData["Success"] = "Test master updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (LimsException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Form", model);
        }
    }

    [HttpPost, HasPermission("Tests.Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, bool isActive)
    {
        try
        {
            SetAuditReason(isActive ? "Test activated" : "Test deactivated");
            await _tests.SetActiveAsync(id, isActive);
            TempData["Success"] = isActive ? "Test activated." : "Test deactivated.";
        }
        catch (LimsException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, HasPermission("Tests.Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            SetAuditReason("Test master deleted");
            await _tests.DeleteAsync(id);
            TempData["Success"] = "Test master deleted.";
        }
        catch (LimsException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    private static TestMaster ToEntity(TestMasterFormViewModel m) => new()
    {
        Code = m.Code.Trim(), Name = m.Name.Trim(), StpReference = m.StpReference,
        Unit = m.Unit, DataType = m.DataType, IsActive = m.IsActive
    };
}
