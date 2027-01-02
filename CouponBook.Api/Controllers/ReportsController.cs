using CouponBook.Business.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ClosedXML.Excel;
using Microsoft.VisualBasic.FileIO;
using System.Globalization;
using System.Text;
using System.IO;

namespace CouponBook.Api.Controllers;

[ApiController]
[Authorize(Policy = "ActiveAdmin")]
[Route("api/admin/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportsService _reportsService;

    public ReportsController(IReportsService reportsService)
    {
        _reportsService = reportsService;
    }

    [HttpGet("sales")]
    public async Task<IActionResult> GetSales(
        [FromQuery] string? period = "month",
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        CancellationToken ct = default)
    {
        var res = await _reportsService.GetSalesReportAsync(period, fromUtc, toUtc, ct);
        return res.Succeeded ? Ok(res.Value) : BadRequest(new { message = res.ErrorCode });
    }

    [HttpGet("gifts")]
    public async Task<IActionResult> GetGifts(
        [FromQuery] string? period = "month",
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        CancellationToken ct = default)
    {
        var res = await _reportsService.GetGiftsReportAsync(period, fromUtc, toUtc, ct);
        return res.Succeeded ? Ok(res.Value) : BadRequest(new { message = res.ErrorCode });
    }

    [HttpGet("uses-by-provider")]
    public async Task<IActionResult> GetUsesByProvider(
        [FromQuery] string? period = "month",
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        CancellationToken ct = default)
    {
        var res = await _reportsService.GetUsesByProviderReportAsync(period, fromUtc, toUtc, ct);
        return res.Succeeded ? Ok(res.Value) : BadRequest(new { message = res.ErrorCode });
    }

    [HttpGet("uses-by-book")]
    public async Task<IActionResult> GetUsesByBook(
        [FromQuery] string? period = "month",
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        CancellationToken ct = default)
    {
        var res = await _reportsService.GetUsesByBookReportAsync(period, fromUtc, toUtc, ct);
        return res.Succeeded ? Ok(res.Value) : BadRequest(new { message = res.ErrorCode });
    }

    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers(
        [FromQuery] string? period = "all",
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        CancellationToken ct = default)
    {
        var res = await _reportsService.GetCustomersReportAsync(period, fromUtc, toUtc, ct);
        return res.Succeeded ? Ok(res.Value) : BadRequest(new { message = res.ErrorCode });
    }

    [HttpGet("daily-reconciliation")]
    public async Task<IActionResult> GetDailyReconciliation(
        [FromQuery] DateTime? dateUtc = null,
        CancellationToken ct = default)
    {
        var res = await _reportsService.GetDailyReconciliationAsync(dateUtc, ct);
        return res.Succeeded ? Ok(res.Value) : BadRequest(new { message = res.ErrorCode });
    }

    [HttpGet("{reportType}/export")]
    public async Task<IActionResult> ExportCsv(
    [FromRoute] string reportType,
    [FromQuery] string? period = "month",
    [FromQuery] DateTime? fromUtc = null,
    [FromQuery] DateTime? toUtc = null,
    [FromQuery] string format = "csv",
    CancellationToken ct = default)
    {
        format = format.Trim().ToLowerInvariant();

        if (format != "csv" && format != "xlsx")
        {
            return BadRequest(new
            {
                message = "unsupported_export_format"
            });
        }

        var res = await _reportsService.ExportCsvAsync(
            reportType, period, fromUtc, toUtc, ct);

        if (!res.Succeeded || res.Value is null)
        {
            return BadRequest(new
            {
                message = res.ErrorCode
            });
        }

        if (format == "csv")
        {
            return File(
                res.Value.ContentBytes,
                res.Value.ContentType,
                res.Value.FileName);
        }

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Report");

        using var stream = new MemoryStream(res.Value.ContentBytes);

        using var reader = new StreamReader(
            stream, Encoding.UTF8, true);

        using var parser = new TextFieldParser(reader);

        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = false;

        var headers = parser.ReadFields() ?? Array.Empty<string>();

        var numericColumns = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase)
    {
        "OrderId", "UserId", "BuyerUserId", "BookId",
        "GiftId", "SenderUserId", "RecipientUserId",
        "ProviderId", "PaymentId", "Subtotal",
        "DiscountAmount", "Amount", "UsesCount",
        "UniqueCustomersCount", "DiscountValueGiven",
        "BillAmountTotal", "BooksSoldCount",
        "RevenueTotal", "TotalSavings",
        "PurchasedBooksCount", "RedemptionsCount",
        "PaymentAmount", "OrderAmount"
    };

        for (int col = 0; col < headers.Length; col++)
        {
            worksheet.Cell(1, col + 1).Value = headers[col];
        }

        int row = 2;

        while (!parser.EndOfData)
        {
            ct.ThrowIfCancellationRequested();

            var fields = parser.ReadFields();

            if (fields is null)
                continue;

            for (int col = 0; col < fields.Length; col++)
            {
                var cell = worksheet.Cell(row, col + 1);
                var value = fields[col];

                if (col < headers.Length
                    && numericColumns.Contains(headers[col])
                    && decimal.TryParse(
                        value,
                        NumberStyles.Number,
                        CultureInfo.InvariantCulture,
                        out var number))
                {
                    cell.Value = (double)number;
                }
                else
                {
                    cell.Value = value;
                }
            }

            row++;
        }

        worksheet.Row(1).Style.Font.Bold = true;
        worksheet.SheetView.FreezeRows(1);
        worksheet.ColumnsUsed().AdjustToContents();

        using var output = new MemoryStream();

        workbook.SaveAs(output);

        return File(
            output.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            Path.ChangeExtension(res.Value.FileName, ".xlsx"));
    }
}