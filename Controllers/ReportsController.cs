using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class ReportsController : LimsController
{
    private readonly IReportService _reports;
    private readonly IProductService _products;

    public ReportsController(IUnitOfWork uow, IReportService reports, IProductService products)
        : base(uow)
    {
        _reports = reports;
        _products = products;
    }

    [HttpGet, HasPermission("Reports.View")]
    public async Task<IActionResult> Index(string report = "sample-status", DateTime? from = null,
        DateTime? to = null, int? productId = null, SampleStatus? status = null)
    {
        var vm = new ReportIndexViewModel
        {
            Report = report, From = from, To = to, ProductId = productId, Status = status,
            Products = (List<Product>)await _products.GetAllAsync()
        };
        vm.Result = await RunReportAsync(report, from, to, productId, status);
        return View(vm);
    }

    private async Task<object?> RunReportAsync(string report, DateTime? from, DateTime? to,
        int? productId, SampleStatus? status) => report switch
    {
        "sample-status" => await _reports.SampleStatusReportAsync(from, to, productId, status),
        "turnaround" => await _reports.TurnaroundReportAsync(from, to),
        "workload" => await _reports.AnalystWorkloadReportAsync(),
        "oos" => await _reports.OosReportAsync(from, to),
        _ => null
    };

    [HttpGet, HasPermission("Reports.View")]
    public async Task<IActionResult> Export(string report, DateTime? from, DateTime? to,
        int? productId, SampleStatus? status)
    {
        try
        {
            var csv = await _reports.ExportCsvAsync(report, from, to, productId, status);
            return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv",
                $"{report}-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv");
        }
        catch (LimsException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { report });
        }
    }
}
