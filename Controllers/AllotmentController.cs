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
public class AllotmentController : LimsController
{
    private readonly IAllotmentService _allotment;

    public AllotmentController(IUnitOfWork uow, IAllotmentService allotment) : base(uow)
        => _allotment = allotment;

    [HttpGet, HasPermission("Allotment.View")]
    public async Task<IActionResult> Index()
    {
        var vm = new AllotmentIndexViewModel
        {
            Workload = await _allotment.GetWorkloadAsync(),
            PendingTests = await _allotment.GetPendingTestsAsync()
        };
        return View(vm);
    }

    [HttpGet, HasPermission("Allotment.Assign")]
    public async Task<IActionResult> Assign(int id)
    {
        var test = await GetTestAsync(id);
        var vm = new AssignTestViewModel
        {
            SampleTestId = id,
            Test = test,
            Analysts = (List<User>)await _allotment.GetAnalystsAsync()
        };
        return View(vm);
    }

    [HttpPost, HasPermission("Allotment.Assign"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(AssignTestViewModel model)
    {
        try
        {
            var user = await CurrentUserAsync();
            SetAuditReason("Test allotted to analyst");
            await _allotment.AssignAsync(model.SampleTestId, model.AnalystId, user, IpAddress);
            TempData["Success"] = "Test allotted.";
            return RedirectToAction(nameof(Index));
        }
        catch (LimsException ex)
        {
            TempData["Error"] = ex.Message;
            model.Analysts = (List<User>)await _allotment.GetAnalystsAsync();
            return View(model);
        }
    }

    private async Task<SampleTest> GetTestAsync(int id)
        => (await _allotment.GetPendingTestsAsync()).FirstOrDefault(x => x.Id == id)
           ?? throw new LimsException("Sample test not found.");
}
