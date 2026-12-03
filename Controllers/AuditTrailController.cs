using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class AuditTrailController : LimsController
{
    private readonly IAuditService _audit;

    public AuditTrailController(IUnitOfWork uow, IAuditService audit) : base(uow) => _audit = audit;

    [HttpGet, HasPermission("Audit.View")]
    public async Task<IActionResult> Index(AuditSearchCriteria criteria)
    {
        criteria.Page = Math.Max(1, criteria.Page);
        criteria.PageSize = criteria.PageSize is < 10 or > 200 ? 25 : criteria.PageSize;

        var (items, total) = await _audit.SearchAsync(criteria);
        var vm = new AuditIndexViewModel
        {
            Criteria = criteria,
            Items = items,
            TotalCount = total,
            EntityNames = (await _audit.GetEntityNamesAsync()).ToList(),
            UserNames = (await _audit.GetUserNamesAsync()).ToList()
        };
        return View(vm);
    }

    [HttpGet, HasPermission("Audit.Export")]
    public async Task<IActionResult> Export(AuditSearchCriteria criteria)
    {
        criteria.PageSize = 50_000;
        var csv = await _audit.ExportCsvAsync(criteria);
        await _audit.LogAsync("Export", "AuditTrail", null, "Audit trail exported",
            User.Identity?.Name, null, IpAddress);
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv",
            $"audit-trail-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv");
    }
}
