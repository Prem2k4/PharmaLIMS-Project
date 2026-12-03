using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class DashboardController : LimsController
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IUnitOfWork uow, IDashboardService dashboard) : base(uow)
    {
        _dashboard = dashboard;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new DashboardViewModel
        {
            Kpis = await _dashboard.GetKpisAsync(),
            StatusCounts = await _dashboard.GetSamplesByStatusAsync(),
            ProductTypeCounts = await _dashboard.GetSamplesByProductTypeAsync(),
            UrgentSamples = await _dashboard.GetUrgentSamplesAsync()
        };
        return View(vm);
    }
}
