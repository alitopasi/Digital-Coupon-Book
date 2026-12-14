using System.Security.Claims;
using CouponBook.Business.Redemptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CouponBook.Api.Controllers;

public record RedeemRequest(
    string Code,
    decimal? BillAmount = null,
    string? QrToken = null
);

[ApiController]
[Route("api/provider/redemptions")]
[Authorize(Roles = "Provider")]
public class RedemptionsController : ControllerBase
{
    private readonly IRedemptionService _r;

    public RedemptionsController(IRedemptionService r) => _r = r;

    private int? TryGetCurrentUserId()
    {
        var raw = User.FindFirstValue("sub")
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue("userId");

        return int.TryParse(raw, out var userId) && userId > 0 ? userId : null;
    }

    [HttpGet("validate/{code}")]
    public async Task<IActionResult> Validate([FromRoute] string code, [FromQuery] string? qrToken = null)
    {
        var userId = TryGetCurrentUserId();
        if (userId is null)
            return Unauthorized(new { message = "Invalid or missing user identifier in token." });

        if (string.IsNullOrWhiteSpace(code) && string.IsNullOrWhiteSpace(qrToken))
            return BadRequest(new { message = "Voucher code or QR token is required." });

        var x = await _r.ValidateAsync(userId.Value, code?.Trim() ?? string.Empty);

        return x.Succeeded
            ? Ok(x.Value)
            : BadRequest(new { code = x.ErrorCode });
    }

    [HttpPost("confirm")]
    public async Task<IActionResult> Confirm([FromBody] RedeemRequest request)
    {
        var userId = TryGetCurrentUserId();
        if (userId is null)
            return Unauthorized(new { message = "Invalid or missing user identifier in token." });

        if (request is null || (string.IsNullOrWhiteSpace(request.Code) && string.IsNullOrWhiteSpace(request.QrToken)))
            return BadRequest(new { message = "Voucher code or QR token is required." });

        if (request.BillAmount is < 0)
            return BadRequest(new { message = "Bill amount cannot be negative." });

        var x = await _r.ConfirmAsync(userId.Value, request.Code?.Trim() ?? string.Empty, request.BillAmount);

        return x.Succeeded
            ? Ok(x.Value)
            : BadRequest(new { code = x.ErrorCode });
    }
}