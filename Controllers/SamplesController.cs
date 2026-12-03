using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class SamplesController : LimsController
{
    private readonly ISampleService _samples;
    private readonly IProductService _products;
    private readonly IOosService _oos;

    public SamplesController(IUnitOfWork uow, ISampleService samples,
        IProductService products, IOosService oos) : base(uow)
    {
        _samples = samples;
        _products = products;
        _oos = oos;
    }

    [HttpGet]
    public async Task<IActionResult> Index(SampleSearchCriteria criteria)
    {
        criteria.Page = Math.Max(1, criteria.Page);
        criteria.PageSize = criteria.PageSize is < 5 or > 100 ? 15 : criteria.PageSize;

        var (items, total) = await _samples.SearchAsync(criteria);
        var vm = new SampleListViewModel
        {
            Criteria = criteria,
            Items = items,
            TotalCount = total,
            Products = (List<Product>)await _products.GetAllAsync()
        };
        return View(vm);
    }

    [HttpGet, HasPermission("Samples.Create")]
    public async Task<IActionResult> Create()
    {
        var vm = new SampleLoginViewModel
        {
            Products = (List<Product>)await _products.GetAllAsync(activeOnly: true)
        };
        return View(vm);
    }

    [HttpPost, HasPermission("Samples.Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SampleLoginViewModel model)
    {
        model.Products = (List<Product>)await _products.GetAllAsync(activeOnly: true);
        if (!ModelState.IsValid) return View(model);

        try
        {
            var user = await CurrentUserAsync();
            SetAuditReason("Sample logged");
            var sample = await _samples.LoginAsync(new SampleLoginInput
            {
                ProductId = model.ProductId,
                BatchNumber = model.BatchNumber,
                Supplier = model.Supplier,
                SampleType = model.SampleType,
                Quantity = model.Quantity,
                Unit = model.Unit,
                ReceivedDate = model.ReceivedDate,
                Priority = model.Priority,
                DueDate = model.DueDate
            }, user, IpAddress);

            TempData["Success"] = $"Sample {sample.SampleNumber} registered.";
            return RedirectToAction(nameof(Details), new { id = sample.Id });
        }
        catch (LimsException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var sample = await _samples.GetDetailsAsync(id);
        var vm = new SampleDetailsViewModel
        {
            Sample = sample,
            Products = (List<Product>)await _products.GetAllAsync(),
            HasOpenOos = await _oos.GetOpenForSampleAsync(id) is not null
        };
        return View(vm);
    }

    // ---------- Status actions (each enforces permission + reason) ----------

    [HttpPost, HasPermission("Samples.Accept"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id) => await RunAction(id, s =>
        _samples.AcceptAsync(id, s, IpAddress), "Sample accepted.");

    [HttpPost, HasPermission("Samples.Reject"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string reason) => await RunAction(id, s =>
        _samples.RejectAsync(id, reason, s, IpAddress), "Sample rejected.");

    [HttpPost, HasPermission("Samples.Hold"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Hold(int id, string reason) => await RunAction(id, s =>
        _samples.HoldAsync(id, reason, s, IpAddress), "Sample placed on hold.");

    [HttpPost, HasPermission("Samples.Hold"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Resume(int id, string reason) => await RunAction(id, s =>
        _samples.ResumeAsync(id, reason, s, IpAddress), "Sample resumed.");

    [HttpPost, HasPermission("Samples.Accept"), ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignTests(int id) => await RunAction(id, s =>
        _samples.AssignTestsAsync(id, s, IpAddress), "Tests assigned from specification.");

    private async Task<IActionResult> RunAction(int id, Func<User, Task> action, string success)
    {
        try
        {
            SetAuditReason(success);
            await action(await CurrentUserAsync());
            TempData["Success"] = success;
        }
        catch (LimsException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }
}
