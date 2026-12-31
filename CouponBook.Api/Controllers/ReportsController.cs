using CouponBook.Business.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
        CancellationToken ct = default)
    {
        var res = await _reportsService.ExportCsvAsync(reportType, period, fromUtc, toUtc, ct);
        if (!res.Succeeded || res.Value is null)
            return BadRequest(new { message = res.ErrorCode });

        return File(res.Value.ContentBytes, res.Value.ContentType, res.Value.FileName);
    }
}