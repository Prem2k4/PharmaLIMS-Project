using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PharmaLIMS.Models;
using PharmaLIMS.Repositories;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PharmaLIMS.Services;

/// <inheritdoc />
public class CoaService : ICoaService
{
    private readonly IUnitOfWork _uow;
    private readonly ISampleService _samples;
    private readonly IConfiguration _config;

    public CoaService(IUnitOfWork uow, ISampleService samples, IConfiguration config)
    {
        _uow = uow;
        _samples = samples;
        _config = config;
    }

    public async Task<CoaData?> GetCoaDataAsync(int sampleId)
    {
        var sample = await _uow.Samples.Query()
            .Include(s => s.Product)
            .Include(s => s.Tests).ThenInclude(t => t.TestMaster)
            .Include(s => s.Tests).ThenInclude(t => t.SpecificationLimit)
            .Include(s => s.Tests).ThenInclude(t => t.CurrentResult)
            .Include(s => s.Approvals).ThenInclude(a => a.Approver)
            .FirstOrDefaultAsync(s => s.Id == sampleId);

        if (sample is null || sample.Status is not (SampleStatus.Approved or SampleStatus.Reported))
            return null;

        var approval = sample.Approvals
            .Where(a => a.Decision == ApprovalDecision.Approved)
            .OrderByDescending(a => a.DecidedAt)
            .FirstOrDefault();

        var data = new CoaData
        {
            CompanyName = _config["Lims:CompanyName"] ?? "PharmaLIMS",
            CompanyAddress = _config["Lims:CompanyAddress"] ?? string.Empty,
            FooterText = _config["Lims:CoaFooterText"] ?? string.Empty,
            SampleNumber = sample.SampleNumber,
            ProductName = $"{sample.Product.Name} ({sample.Product.Code})",
            ProductCode = sample.Product.Code,
            BatchNumber = sample.BatchNumber,
            SampleType = sample.SampleType.ToString(),
            ReceivedDate = sample.ReceivedDate,
            GeneratedAt = DateTime.UtcNow,
            ApproverName = approval?.Approver?.FullName,
            ApprovedAt = approval?.DecidedAt
        };

        foreach (var test in sample.Tests.OrderBy(t => t.TestMaster.Name))
        {
            var result = test.CurrentResult;
            var limit = test.SpecificationLimit;
            data.Tests.Add(new CoaTestRow
            {
                TestName = test.TestMaster.Name,
                Specification = FormatLimit(limit, test.TestMaster),
                Result = FormatResult(result, test.TestMaster),
                Unit = limit?.Unit ?? test.TestMaster.Unit ?? string.Empty,
                Outcome = result?.Outcome.ToString() ?? "Pending"
            });
        }

        return data;
    }

    public async Task<byte[]> GeneratePdfAsync(int sampleId)
    {
        var data = await GetCoaDataAsync(sampleId)
            ?? throw new LimsException("COA is only available for approved samples.");
        return BuildDocument(data).GeneratePdf();
    }

    public async Task<byte[]> IssueAsync(int sampleId, User user)
    {
        var pdf = await GeneratePdfAsync(sampleId);

        var sample = await _uow.Samples.GetByIdAsync(sampleId)
            ?? throw new LimsException("Sample not found.");
        if (sample.Status == SampleStatus.Approved)
            _samples.Transition(sample, SampleStatus.Reported, user, "COA issued", DateTime.UtcNow);
        await _uow.SaveChangesAsync();

        return pdf;
    }

    private static string FormatLimit(SpecificationLimit? limit, TestMaster test) => test.DataType switch
    {
        TestDataType.Numeric when limit is { MinValue: not null, MaxValue: not null } =>
            $"{limit.MinValue} – {limit.MaxValue}",
        TestDataType.Numeric when limit?.MinValue is not null => $"NLT {limit.MinValue}",
        TestDataType.Numeric when limit?.MaxValue is not null => $"NMT {limit.MaxValue}",
        TestDataType.Text or TestDataType.PassFail => limit?.AcceptanceText ?? "—",
        _ => "—"
    };

    private static string FormatResult(TestResult? result, TestMaster test) => result switch
    {
        null => "—",
        _ when test.DataType == TestDataType.Text => result.TextValue ?? "—",
        _ when test.DataType == TestDataType.PassFail => result.PassFailValue == true ? "Pass" : "Fail",
        _ => result.NumericValue?.ToString() ?? "—"
    };

    private IDocument BuildDocument(CoaData d)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10));

                // Header
                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text(d.CompanyName).FontSize(18).Bold();
                            c.Item().Text(d.CompanyAddress).FontSize(9).FontColor(Colors.Grey.Darken1);
                        });
                        row.ConstantItem(180).AlignRight().Text("CERTIFICATE OF ANALYSIS")
                            .FontSize(16).Bold().FontColor(Colors.Blue.Darken2);
                    });
                    col.Item().PaddingTop(8).LineHorizontal(1).LineColor(Colors.Blue.Darken2);
                });

                // Meta
                page.Content().PaddingTop(16).Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        Meta(row, "Sample No.", d.SampleNumber);
                        Meta(row, "Product", d.ProductName);
                        Meta(row, "Batch No.", d.BatchNumber);
                    });
                    col.Item().PaddingTop(4).Row(row =>
                    {
                        Meta(row, "Sample Type", d.SampleType);
                        Meta(row, "Received", d.ReceivedDate.ToString("dd-MMM-yyyy"));
                        Meta(row, "Generated", d.GeneratedAt.ToString("dd-MMM-yyyy HH:mm 'UTC'"));
                    });

                    // Results table
                    col.Item().PaddingTop(20).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(3);  // Test
                            c.RelativeColumn(2);  // Specification
                            c.RelativeColumn(1.5f);// Result
                            c.RelativeColumn(1);    // Unit
                            c.RelativeColumn(1.2f);// Status
                        });

                        table.Header(h =>
                        {
                            HeaderCell(h, "Test");
                            HeaderCell(h, "Specification");
                            HeaderCell(h, "Result");
                            HeaderCell(h, "Unit");
                            HeaderCell(h, "Status");
                        });

                        foreach (var t in d.Tests)
                        {
                            var outcome = t.Outcome;
                            table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(5)
                                .Text(t.TestName);
                            table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(5)
                                .Text(t.Specification);
                            table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(5)
                                .Text(t.Result);
                            table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(5)
                                .Text(t.Unit);
                            table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(5)
                                .Text(outcome).FontColor(outcome == "Pass" ? Colors.Green.Darken2 : Colors.Red.Darken2).Bold();
                        }
                    });

                    // Approval block
                    col.Item().PaddingTop(30).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Approved by").FontSize(9).FontColor(Colors.Grey.Darken1);
                            c.Item().PaddingTop(18).LineHorizontal(0.5f).LineColor(Colors.Black);
                            c.Item().Text(d.ApproverName ?? "—").FontSize(10);
                        });
                        row.ConstantItem(200).Column(c =>
                        {
                            c.Item().Text("Date of approval").FontSize(9).FontColor(Colors.Grey.Darken1);
                            c.Item().PaddingTop(18).LineHorizontal(0.5f).LineColor(Colors.Black);
                            c.Item().Text(d.ApprovedAt?.ToString("dd-MMM-yyyy HH:mm 'UTC'") ?? "—").FontSize(10);
                        });
                    });
                });

                page.Footer().AlignCenter().Text(d.FooterText).FontSize(8).FontColor(Colors.Grey.Darken1);
            });
        });
    }

    private static void Meta(RowDescriptor row, string label, string value)
    {
        row.RelativeItem().Text(text =>
        {
            text.Span($"{label}: ").FontSize(9).FontColor(Colors.Grey.Darken1);
            text.Span(value).FontColor(Colors.Black);
        });
    }

    private static void HeaderCell(TableCellDescriptor h, string text)
        => h.Cell().Background(Colors.Blue.Darken2).Padding(5).Text(text).FontColor(Colors.White).Bold();
}
