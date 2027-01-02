using System.ComponentModel.DataAnnotations;
using CouponBook.Business.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CouponBook.Api.Controllers;

[ApiController]
[Route("api/provider/dashboard")]
[Authorize(Roles = "Provider")]
public class ProviderDashboardController : ControllerBase
{
    private readonly IProviderDashboardService
        _dashboardService;

    public ProviderDashboardController(
        IProviderDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    // ==============================
    // Get Provider Dashboard
    // ==============================

    [HttpGet]
    public async Task<IActionResult> GetDashboard(
        [FromQuery] string period = "month",
        [FromQuery] DateTimeOffset? fromUtc = null,
        [FromQuery] DateTimeOffset? toUtc = null,
        [FromQuery, Range(1, 10000000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 25,
        CancellationToken ct = default)
    {
        // Get authenticated user ID

        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out var currentUserId) ||
            currentUserId <= 0)
        {
            return Unauthorized();
        }

        var result =
            await _dashboardService.GetDashboardAsync(
                currentUserId,
                period,
                fromUtc,
                toUtc,
                page,
                pageSize,
                ct);

        if (!result.Succeeded)
        {
            if (result.ErrorCode ==
                "provider_access_denied")
            {
                return Forbid();
            }

            return BadRequest(new
            {
                code = result.ErrorCode
            });
        }

        return Ok(result.Value);
    }
}