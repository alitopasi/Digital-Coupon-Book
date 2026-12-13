using System.ComponentModel.DataAnnotations;
using CouponBook.Business.Sales;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

public record CreatePromoCodeRequest(
    [Required, StringLength(50)] string Code,
    [Required] PromoDiscountType DiscountType,
    [Range(0.001, 1000000)] decimal DiscountValue,
    [Required] DateTime ValidFrom,
    [Required] DateTime ValidTo,
    [Range(1, int.MaxValue)] int TotalUsageLimit,
    [Range(1, int.MaxValue)] int PerCustomerLimit = 1,
    List<int>? BookIds = null);

public record TogglePromoCodeRequest(bool IsActive);

public record RefundPaymentRequest(
    [Required, StringLength(100)] string Reason);

[ApiController]
[Route("api/admin/sales")]
[Authorize(Roles = "Admin")]
public class AdminSalesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPurchaseService _purchases;

    public AdminSalesController(AppDbContext db, IPurchaseService purchases)
    {
        _db = db;
        _purchases = purchases;
    }

    [HttpGet("promo-codes")]
    public async Task<IActionResult> GetPromoCodes(CancellationToken cancellationToken)
    {
        if (!await IsActiveAdminAsync(cancellationToken))
            return Forbid();

        var promos = await _db.PromoCodes
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Code,
                x.DiscountType,
                x.DiscountValue,
                x.ValidFrom,
                x.ValidTo,
                x.TotalUsageLimit,
                x.PerCustomerLimit,
                x.IsActive,
                BookIds = x.Books.Select(b => b.BookId).ToList()
            })
            .ToListAsync(cancellationToken);

        return Ok(promos);
    }

    [HttpPost("promo-codes")]
    public async Task<IActionResult> CreatePromoCode(
        CreatePromoCodeRequest request,
        CancellationToken cancellationToken)
    {
        if (!await IsActiveAdminAsync(cancellationToken))
            return Forbid();

        if (request.ValidTo <= request.ValidFrom)
            return BadRequest(new { code = "invalid_date_range" });

        if (request.DiscountType == PromoDiscountType.Percentage && request.DiscountValue > 100)
            return BadRequest(new { code = "invalid_percentage" });

        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        var exists = await _db.PromoCodes.AnyAsync(
            x => x.Code.ToUpper() == normalizedCode,
            cancellationToken);

        if (exists)
            return Conflict(new { code = "promo_code_exists" });

        var promo = new PromoCode
        {
            Code = normalizedCode,
            DiscountType = request.DiscountType,
            DiscountValue = request.DiscountValue,
            ValidFrom = request.ValidFrom,
            ValidTo = request.ValidTo,
            TotalUsageLimit = request.TotalUsageLimit,
            PerCustomerLimit = request.PerCustomerLimit,
            IsActive = true
        };

        if (request.BookIds is { Count: > 0 })
        {
            var distinctBookIds = request.BookIds.Distinct().ToList();
            promo.Books = distinctBookIds
                .Select(bookId => new PromoCodeBook { BookId = bookId })
                .ToList();
        }

        _db.PromoCodes.Add(promo);
        await _db.SaveChangesAsync(cancellationToken);

        return StatusCode(201, new { id = promo.Id, code = promo.Code });
    }

    [HttpPatch("promo-codes/{id:int}/status")]
    public async Task<IActionResult> SetPromoCodeStatus(
        int id,
        TogglePromoCodeRequest request,
        CancellationToken cancellationToken)
    {
        if (!await IsActiveAdminAsync(cancellationToken))
            return Forbid();

        var promo = await _db.PromoCodes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (promo is null)
            return NotFound(new { code = "promo_not_found" });

        promo.IsActive = request.IsActive;
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { promo.Id, promo.Code, promo.IsActive });
    }

    [HttpPost("payments/{paymentId:int}/refund")]
    public async Task<IActionResult> RefundPayment(
        int paymentId,
        RefundPaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await IsActiveAdminAsync(cancellationToken))
            return Forbid();

        if (!int.TryParse(User.FindFirst("sub")?.Value, out var adminId))
            return Unauthorized();

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _purchases.RefundPaymentAsync(paymentId, request.Reason, adminId, ip);

        if (!result.Succeeded)
            return BadRequest(new { code = result.ErrorCode, errors = result.Errors });

        return Ok(new { status = result.Value });
    }

    private Task<bool> IsActiveAdminAsync(CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var adminId))
            return Task.FromResult(false);

        return _db.Users.AnyAsync(
            user => user.Id == adminId && user.IsAdmin && user.Status == UserStatus.Active,
            cancellationToken);
    }
    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs([FromQuery] string? entityType = null, [FromQuery] string? action = null, [FromQuery] string? result = null, [FromQuery] int take=100)
    {
        var limit=Math.Clamp(take, 1, 500);

        var query=_db.ActivityLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(entityType))
            query = query.Where(x=>x.EntityType==entityType.Trim());

        if(!string.IsNullOrWhiteSpace(action))
            query=query.Where(x=>x.Action==action.Trim());

        if (!string.IsNullOrWhiteSpace(result))
            query = query.Where(x=>x.Result==result.Trim());

        var logs = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Take(limit)
            .Select(x=> new
            {
                x.Id,
                x.ActorId,
                x.ActorType,
                x.Action,
                x.EntityType,
                x.EntityId,
                x.AdminId,
                x.Result,
                x.Reason,
                x.MetadataJson,
                x.Ip,
                x.CreatedAt
            })
            .ToListAsync();
        return Ok(logs);
    }
}