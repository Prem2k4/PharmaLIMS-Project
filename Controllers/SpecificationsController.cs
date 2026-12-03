using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class SpecificationsController : LimsController
{
    private readonly ISpecificationService _specs;
    private readonly IProductService _products;
    private readonly ITestMasterService _tests;

    public SpecificationsController(IUnitOfWork uow, ISpecificationService specs,
        IProductService products, ITestMasterService tests) : base(uow)
    {
        _specs = specs;
        _products = products;
        _tests = tests;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var specs = await _specs.GetAllAsync();
        return View(new SpecificationIndexViewModel
        {
            Specifications = specs.ToList(),
            Products = (List<Product>)await _products.GetAllAsync()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var spec = await _specs.GetByIdAsync(id);
        if (spec is null) return NotFound();

        var vm = new SpecificationDetailsViewModel
        {
            Specification = spec,
            AvailableTests = (List<TestMaster>)await _tests.GetAllAsync(activeOnly: true),
            Products = (List<Product>)await _products.GetAllAsync()
        };
        return View(vm);
    }

    [HttpGet, HasPermission("Specifications.Edit")]
    public async Task<IActionResult> EditLimits(int id)
    {
        var spec = await _specs.GetByIdAsync(id);
        if (spec is null) return NotFound();
        if (spec.Status != SpecificationStatus.Draft)
        {
            TempData["Error"] = "Only Draft specifications can be edited.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var vm = new SpecificationLimitsFormViewModel { SpecificationId = id };
        var existing = spec.Limits.ToDictionary(l => l.TestMasterId);
        foreach (var test in await _tests.GetAllAsync(activeOnly: true))
        {
            existing.TryGetValue(test.Id, out var limit);
            vm.Rows.Add(new LimitRowViewModel
            {
                TestMasterId = test.Id,
                TestName = test.Name,
                DataType = test.DataType,
                MinValue = limit?.MinValue,
                MaxValue = limit?.MaxValue,
                AcceptanceText = limit?.AcceptanceText,
                Unit = limit?.Unit ?? test.Unit
            });
        }
        return View(vm);
    }

    [HttpPost, HasPermission("Specifications.Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLimits(SpecificationLimitsFormViewModel model)
    {
        try
        {
            SetAuditReason("Specification limits updated");
            var limits = model.Rows
                .Where(r => r.MinValue.HasValue || r.MaxValue.HasValue || !string.IsNullOrWhiteSpace(r.AcceptanceText))
                .Select(r => new SpecificationLimit
                {
                    TestMasterId = r.TestMasterId,
                    MinValue = r.MinValue,
                    MaxValue = r.MaxValue,
                    AcceptanceText = r.AcceptanceText,
                    Unit = r.Unit
                });
            await _specs.UpdateDraftLimitsAsync(model.SpecificationId, limits);
            TempData["Success"] = "Limits saved.";
        }
        catch (LimsException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id = model.SpecificationId });
    }

    [HttpPost, HasPermission("Specifications.Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> NewVersion(int productId, string changeReason)
    {
        try
        {
            SetAuditReason($"New specification version: {changeReason}");
            var draft = await _specs.CreateDraftVersionAsync(productId, changeReason);
            TempData["Success"] = $"Draft version {draft.Version} created.";
            return RedirectToAction(nameof(EditLimits), new { id = draft.Id });
        }
        catch (LimsException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost, HasPermission("Specifications.Approve"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id, string reason)
    {
        try
        {
            var user = await CurrentUserAsync();
            SetAuditReason($"Specification activated: {reason}");
            await _specs.ActivateAsync(id, reason, user);
            TempData["Success"] = "Specification activated.";
        }
        catch (LimsException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }
}
