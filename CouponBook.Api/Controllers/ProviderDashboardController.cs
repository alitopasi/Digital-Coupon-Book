using System.Security.Claims;
using CouponBook.Business.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CouponBook.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/provider/dashboard")]
public class ProviderDashboardController : ControllerBase
{
    private readonly IProviderDashboardService _dashboardService;

    public ProviderDashboardController(
        IProviderDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    private int? GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue("sub")
                  ?? User.FindFirstValue("userId");

        return int.TryParse(raw, out var id) && id > 0 ? id : null;
    }

    [HttpGet]
    public async Task<IActionResult> GetDashboard(
        [FromQuery] string? period = "month",
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        [FromQuery] int? providerUserId = null,
        CancellationToken ct = default)
    {
        var currentUserId = GetCurrentUserId();

        if (currentUserId is null)
            return Unauthorized();

        var result = await _dashboardService.GetDashboardAsync(
            currentUserId.Value,
            period,
            fromUtc,
            toUtc,
            providerUserId,
            ct);

        if (!result.Succeeded)
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorCode });

        return Ok(result.Value);
    }

    [HttpGet("monthly-summary")]
    public async Task<IActionResult> GetMonthlySummary(
        [FromQuery] int? year = null,
        [FromQuery] int? month = null,
        [FromQuery] int? providerUserId = null,
        CancellationToken ct = default)
    {
        var currentUserId = GetCurrentUserId();

        if (currentUserId is null)
            return Unauthorized();

        var result = await _dashboardService.GetMonthlySummaryAsync(
            currentUserId.Value,
            year,
            month,
            providerUserId,
            ct);

        if (!result.Succeeded)
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorCode });

        return Ok(result.Value);
    }

    [HttpGet("monthly-summary/export")]
    public async Task<IActionResult> ExportMonthlySummary(
        [FromQuery] int? year = null,
        [FromQuery] int? month = null,
        [FromQuery] int? providerUserId = null,
        CancellationToken ct = default)
    {
        var currentUserId = GetCurrentUserId();

        if (currentUserId is null)
            return Unauthorized();

        var result =
            await _dashboardService.GetMonthlySummaryPrintableAsync(
                currentUserId.Value,
                year,
                month,
                providerUserId,
                ct);

        if (!result.Succeeded || result.Value is null)
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = result.ErrorCode });

        return File(
            result.Value.ContentBytes,
            result.Value.ContentType,
            result.Value.FileName);
    }
}