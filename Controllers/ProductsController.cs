using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class ProductsController : LimsController
{
    private readonly IProductService _products;

    public ProductsController(IUnitOfWork uow, IProductService products) : base(uow)
        => _products = products;

    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        var items = await _products.GetAllAsync(search: search);
        return View(items);
    }

    [HttpGet, HasPermission("Products.Create")]
    public IActionResult Create() => View("Form", new ProductFormViewModel());

    [HttpPost, HasPermission("Products.Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        if (!ModelState.IsValid) return View("Form", model);
        try
        {
            SetAuditReason("Product created");
            await _products.CreateAsync(ToEntity(model));
            TempData["Success"] = "Product created.";
            return RedirectToAction(nameof(Index));
        }
        catch (LimsException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Form", model);
        }
    }

    [HttpGet, HasPermission("Products.Edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _products.GetByIdAsync(id);
        if (product is null) return NotFound();
        return View("Form", ToVm(product));
    }

    [HttpPost, HasPermission("Products.Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
    {
        if (!ModelState.IsValid) return View("Form", model);
        try
        {
            SetAuditReason("Product updated");
            var entity = ToEntity(model);
            entity.Id = id;
            await _products.UpdateAsync(entity);
            TempData["Success"] = "Product updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (LimsException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Form", model);
        }
    }

    [HttpPost, HasPermission("Products.Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, bool isActive)
    {
        try
        {
            SetAuditReason(isActive ? "Product activated" : "Product deactivated");
            await _products.SetActiveAsync(id, isActive);
            TempData["Success"] = isActive ? "Product activated." : "Product deactivated.";
        }
        catch (LimsException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, HasPermission("Products.Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            SetAuditReason("Product deleted");
            await _products.DeleteAsync(id);
            TempData["Success"] = "Product deleted.";
        }
        catch (LimsException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    private static ProductFormViewModel ToVm(Product p) => new()
    {
        Id = p.Id, Code = p.Code, Name = p.Name, ProductType = p.ProductType,
        Grade = p.Grade, Supplier = p.Supplier, StorageCondition = p.StorageCondition,
        IsActive = p.IsActive
    };

    private static Product ToEntity(ProductFormViewModel m) => new()
    {
        Code = m.Code.Trim(), Name = m.Name.Trim(), ProductType = m.ProductType,
        Grade = m.Grade, Supplier = m.Supplier, StorageCondition = m.StorageCondition,
        IsActive = m.IsActive
    };
}
