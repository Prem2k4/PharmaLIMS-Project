using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class ApprovalController : LimsController
{
    private readonly IApprovalService _approvals;
    private readonly ICoaService _coa;

    public ApprovalController(IUnitOfWork uow, IApprovalService approvals, ICoaService coa)
        : base(uow)
    {
        _approvals = approvals;
        _coa = coa;
    }

    [HttpGet, HasPermission("Approval.View")]
    public async Task<IActionResult> Index()
        => View(new ApprovalQueueViewModel { Items = await _approvals.GetQueueAsync() });

    [HttpGet, HasPermission("Approval.Perform")]
    public async Task<IActionResult> Details(int id)
    {
        var sample = await _approvals.GetForApprovalAsync(id);
        return View(new ApprovalViewModel { SampleId = id, Sample = sample });
    }

    [HttpPost, HasPermission("Approval.Perform"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(ApprovalViewModel model)
    {
        try
        {
            var user = await CurrentUserAsync();
            SetAuditReason($"Sample {model.Decision}");
            await _approvals.DecideAsync(model.SampleId, model.Decision, model.Comment,
                model.Password, user, IpAddress);
            TempData["Success"] = $"Sample {model.Decision.ToString().ToLowerInvariant()}.";
            return RedirectToAction(nameof(Index));
        }
        catch (LimsException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            model.Sample = await _approvals.GetForApprovalAsync(model.SampleId);
            return View("Details", model);
        }
    }

    [HttpPost, HasPermission("Coa.Generate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateCoa(int id)
    {
        try
        {
            var user = await CurrentUserAsync();
            SetAuditReason("COA generated");
            var pdf = await _coa.IssueAsync(id, user);
            var sample = await _approvals.GetForApprovalAsync(id);
            return File(pdf, "application/pdf", $"COA-{sample.SampleNumber}.pdf");
        }
        catch (LimsException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpGet, HasPermission("Coa.View")]
    public async Task<IActionResult> ViewCoa(int id)
    {
        try
        {
            var pdf = await _coa.GeneratePdfAsync(id);
            return File(pdf, "application/pdf");
        }
        catch (LimsException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction("Details", "Samples", new { id });
        }
    }
}
