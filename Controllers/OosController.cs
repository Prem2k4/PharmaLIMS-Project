using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class OosController : LimsController
{
    private readonly IOosService _oos;

    public OosController(IUnitOfWork uow, IOosService oos) : base(uow) => _oos = oos;

    [HttpGet, HasPermission("Oos.View")]
    public async Task<IActionResult> Index(OosStatus? status)
    {
        var items = await _oos.GetAllAsync(status);
        return View(new OosIndexViewModel { Items = items, StatusFilter = status });
    }

    [HttpGet, HasPermission("Oos.View")]
    public async Task<IActionResult> Details(int id)
    {
        var oos = await _oos.GetByIdAsync(id);
        if (oos is null) return NotFound();
        ViewBag.Oos = oos;
        return View(new OosStageViewModel
        {
            Id = id,
            Findings = oos.PhaseIFindings ?? oos.SupervisorFindings,
            Conclusion = oos.Conclusion,
            Decision = oos.QualityDecision,
            Reason = oos.QualityDecisionReason
        });
    }

    // ---------- Stage actions ----------

    [HttpPost, HasPermission("Oos.Investigate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> StartPhaseI(int id) => await Run(id, o =>
        _oos.StartPhaseIAsync(id, o), "Phase I investigation started.");

    [HttpPost, HasPermission("Oos.Investigate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CompletePhaseI(int id, string findings) => await Run(id, o =>
        _oos.CompletePhaseIAsync(id, findings, o), "Phase I findings recorded.");

    [HttpPost, HasPermission("Oos.Investigate"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Supervisor(int id, string findings) => await Run(id, o =>
        _oos.RecordSupervisorFindingsAsync(id, findings, o), "Supervisor findings recorded.");

    [HttpPost, HasPermission("Oos.Conclude"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Conclusion(int id, string conclusion) => await Run(id, o =>
        _oos.RecordConclusionAsync(id, conclusion, o), "Conclusion recorded.");

    [HttpPost, HasPermission("Oos.Approve"), ValidateAntiForgeryToken]
    public async Task<IActionResult> QaApprove(int id, OosQualityDecision decision, string reason, string password)
    {
        try
        {
            var user = await CurrentUserAsync();
            SetAuditReason($"OOS QA decision: {decision}");
            await _oos.QaApproveAsync(id, decision, reason, password, user, IpAddress);
            TempData["Success"] = "OOS investigation closed with QA concurrence.";
        }
        catch (LimsException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> Run(int id, Func<User, Task> action, string success)
    {
        try
        {
            var user = await CurrentUserAsync();
            SetAuditReason(success);
            await action(user);
            TempData["Success"] = success;
        }
        catch (LimsException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }
}
