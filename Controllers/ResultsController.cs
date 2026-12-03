using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaLIMS.Infrastructure;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using PharmaLIMS.Services;
using PharmaLIMS.ViewModels;

namespace PharmaLIMS.Controllers;

[Authorize]
public class ResultsController : LimsController
{
    private readonly IResultService _results;
    private readonly ISpecificationService _specs;

    public ResultsController(IUnitOfWork uow, IResultService results, ISpecificationService specs)
        : base(uow)
    {
        _results = results;
        _specs = specs;
    }

    [HttpGet, HasPermission("Results.View")]
    public async Task<IActionResult> Index()
    {
        var user = await CurrentUserAsync();
        var items = await _results.GetQueueAsync(user.Id);
        return View(new ResultQueueViewModel { Items = items });
    }

    [HttpGet, HasPermission("Results.Enter")]
    public async Task<IActionResult> Entry(int id)
    {
        var test = await _results.GetForEntryAsync(id);
        return View(BuildEntryVm(test));
    }

    [HttpPost, HasPermission("Results.Enter"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Entry(int id, ResultEntryViewModel model)
    {
        try
        {
            var user = await CurrentUserAsync();
            SetAuditReason("Result entered");
            await _results.EnterResultAsync(id, ToInput(model), user, IpAddress);
            TempData["Success"] = "Result saved.";
            return RedirectToAction(nameof(Index));
        }
        catch (LimsException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            var test = await _results.GetForEntryAsync(id);
            var vm = BuildEntryVm(test);
            vm.NumericValue = model.NumericValue;
            vm.TextValue = model.TextValue;
            vm.PassFailValue = model.PassFailValue;
            vm.Comments = model.Comments;
            return View(vm);
        }
    }

    [HttpGet, HasPermission("Results.Correct")]
    public async Task<IActionResult> Correct(int resultId)
    {
        var result = await GetResultAsync(resultId);
        return View(new CorrectResultViewModel
        {
            TestResultId = result.Id,
            NumericValue = result.NumericValue,
            TextValue = result.TextValue,
            PassFailValue = result.PassFailValue,
            Comments = result.Comments
        });
    }

    [HttpPost, HasPermission("Results.Correct"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Correct(CorrectResultViewModel model)
    {
        try
        {
            var user = await CurrentUserAsync();
            SetAuditReason($"Result corrected: {model.Reason}");
            await _results.CorrectResultAsync(model.TestResultId, new ResultInput
            {
                NumericValue = model.NumericValue,
                TextValue = model.TextValue,
                PassFailValue = model.PassFailValue,
                Comments = model.Comments
            }, model.Reason, user, IpAddress);
            TempData["Success"] = "Correction saved as a new version.";
            return RedirectToAction(nameof(Entry), new { id = await ResultTestIdAsync(model.TestResultId) });
        }
        catch (LimsException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    private Task<int> ResultTestIdAsync(int resultId)
        => _results.GetResultAsync(resultId).ContinueWith(t => t.Result.SampleTestId);

    private Task<TestResult> GetResultAsync(int id) => _results.GetResultAsync(id);

    private ResultEntryViewModel BuildEntryVm(SampleTest test)
    {
        var result = test.CurrentResult;
        return new ResultEntryViewModel
        {
            SampleTestId = test.Id,
            SampleNumber = test.Sample.SampleNumber,
            ProductName = test.Sample.Product.Name,
            BatchNumber = test.Sample.BatchNumber,
            TestName = test.TestMaster.Name,
            DataType = test.TestMaster.DataType,
            Unit = test.SpecificationLimit?.Unit ?? test.TestMaster.Unit,
            Specification = FormatSpec(test.SpecificationLimit, test.TestMaster.DataType),
            Status = test.Status,
            CurrentResult = result,
            Versions = result?.Versions.OrderByDescending(v => v.VersionNumber).ToList() ?? new()
        };
    }

    private static string FormatSpec(SpecificationLimit? limit, TestDataType type) => type switch
    {
        TestDataType.Numeric when limit is { MinValue: not null, MaxValue: not null } =>
            $"{limit.MinValue} – {limit.MaxValue}",
        TestDataType.Numeric when limit?.MinValue is not null => $"NLT {limit.MinValue}",
        TestDataType.Numeric when limit?.MaxValue is not null => $"NMT {limit.MaxValue}",
        _ => limit?.AcceptanceText ?? "—"
    };

    private static ResultInput ToInput(ResultEntryViewModel m) => new()
    {
        NumericValue = m.NumericValue,
        TextValue = m.TextValue,
        PassFailValue = m.PassFailValue,
        Comments = m.Comments
    };
}
