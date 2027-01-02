using System.Security.Claims;
using CouponBook.Business.Redemptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CouponBook.Api.Controllers;

public record ScanVoucherRequest(string? Code = null, string? ManualCode = null, string? QrToken = null);
public record ConfirmRedemptionRequest(string? Code = null, string? QrToken = null, decimal? BillAmount = null);

[ApiController]
[Authorize]
public class RedemptionsController : ControllerBase
{
    private readonly IRedemptionService _redemptionService;

    public RedemptionsController(IRedemptionService redemptionService)
    {
        _redemptionService = redemptionService;
    }

    private int? GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue("sub")
                  ?? User.FindFirstValue("userId");

        return int.TryParse(raw, out var id) && id > 0 ? id : null;
    }

    [Authorize(Roles = "Customer")]
    [HttpGet("api/customer/vouchers/{id:int}/qr")]
    public async Task<IActionResult> GetQr([FromRoute] int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var result = await _redemptionService.GenerateQrAsync(id, userId.Value, ct);
        if (!result.Succeeded)
        {
            return result.ErrorCode == "voucher_not_found"
                ? NotFound(new { message = result.ErrorCode })
                : BadRequest(new { message = result.ErrorCode });
        }

        return Ok(result.Value);
    }

    [Authorize(Roles = "Provider")]
    [HttpPost("api/provider/redemptions/scan")]
    [HttpPost("api/provider/redemptions/preview")]
    public async Task<IActionResult> Scan([FromBody] ScanVoucherRequest request, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        if (request is null)
            return BadRequest(new { message = InvalidCodeMessageOrDefault() });

        var effectiveCode = !string.IsNullOrWhiteSpace(request.Code) ? request.Code : request.ManualCode;
        var result = await _redemptionService.ValidateWithQrAsync(userId.Value, effectiveCode, request.QrToken, ct);

        return result.Succeeded
            ? Ok(result.Value)
            : BadRequest(new { message = result.ErrorCode });
    }

    [Authorize(Roles = "Provider")]
    [HttpPost("api/provider/redemptions/confirm")]
    public async Task<IActionResult> Confirm([FromBody] ConfirmRedemptionRequest request, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        if (request is null)
            return BadRequest(new { message = "Request body is required." });

        if (request.BillAmount is < 0)
            return BadRequest(new { message = "invalid_bill_amount" });

        var result = await _redemptionService.ConfirmWithQrAsync(userId.Value, request.Code, request.QrToken, request.BillAmount, ct);
        return result.Succeeded
            ? Ok(result.Value)
            : BadRequest(new { message = result.ErrorCode });
    }

    private static string InvalidCodeMessageOrDefault() => "Invalid code";
}