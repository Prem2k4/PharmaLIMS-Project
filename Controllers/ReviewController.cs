using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class ReviewController : LimsController
{
    private readonly IReviewService _reviews;
    private readonly ISpecificationService _specs;

    public ReviewController(IUnitOfWork uow, IReviewService reviews, ISpecificationService specs)
        : base(uow)
    {
        _reviews = reviews;
        _specs = specs;
    }

    [HttpGet, HasPermission("Review.View")]
    public async Task<IActionResult> Index()
        => View(new ReviewQueueViewModel { Items = await _reviews.GetQueueAsync() });

    [HttpGet, HasPermission("Review.Perform")]
    public async Task<IActionResult> Review(int id)
    {
        var test = await _reviews.GetForReviewAsync(id);
        var result = test.CurrentResult;
        var vm = new ReviewViewModel
        {
            SampleTestId = test.Id,
            SampleNumber = test.Sample.SampleNumber,
            ProductName = test.Sample.Product.Name,
            TestName = test.TestMaster.Name,
            AnalystName = test.Analyst?.FullName ?? "—",
            ResultSummary = FormatResult(result, test.TestMaster.DataType),
            Specification = FormatSpec(test.SpecificationLimit, test.TestMaster.DataType),
            Outcome = result?.Outcome,
            PreviousReviews = test.Reviews.OrderByDescending(r => r.ReviewedAt).ToList()
        };
        return View(vm);
    }

    [HttpPost, HasPermission("Review.Perform"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(ReviewViewModel model)
    {
        try
        {
            var user = await CurrentUserAsync();
            SetAuditReason($"Result {model.Action}");
            await _reviews.ReviewAsync(model.SampleTestId, model.Action, model.Comment,
                model.Password, user, IpAddress);
            TempData["Success"] = "Review recorded and signed.";
            return RedirectToAction(nameof(Index));
        }
        catch (LimsException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    private static string FormatResult(TestResult? r, TestDataType type) => r switch
    {
        null => "—",
        _ when type == TestDataType.Text => r.TextValue ?? "—",
        _ when type == TestDataType.PassFail => r.PassFailValue == true ? "Pass" : "Fail",
        _ => r.NumericValue?.ToString() ?? "—"
    };

    private static string FormatSpec(SpecificationLimit? limit, TestDataType type) => type switch
    {
        TestDataType.Numeric when limit is { MinValue: not null, MaxValue: not null } =>
            $"{limit.MinValue} – {limit.MaxValue}",
        TestDataType.Numeric when limit?.MinValue is not null => $"NLT {limit.MinValue}",
        TestDataType.Numeric when limit?.MaxValue is not null => $"NMT {limit.MaxValue}",
        _ => limit?.AcceptanceText ?? "—"
    };
}
