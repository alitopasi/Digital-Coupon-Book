using CouponBook.Api.Dtos;
using CouponBook.Business.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace CouponBook.Api.Controllers;

public sealed record ValidatePromoCodeRequest(
    [Required, MaxLength(50)] string PromoCode);

[ApiController]
[Route("api")]
[Authorize(Roles = "Customer")]
public class PurchaseController : ControllerBase
{
    private readonly IPurchaseService _p;

    public PurchaseController(IPurchaseService p) => _p = p;

    private int U => int.Parse(User.FindFirst("sub")!.Value);

    [HttpPost("books/{id:int}/promo-code/validate")]
    public async Task<IActionResult> ValidatePromoCode(
        int id,
        ValidatePromoCodeRequest request,
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out var userId))
        {
            return Unauthorized();
        }

        var result = await _p.ValidatePromoCodeAsync(
            userId,
            id,
            request.PromoCode,
            cancellationToken);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                code = result.ErrorCode,
                errors = result.Errors
            });
        }

        return Ok(result.Value);
    }

    [HttpPost("books/{id:int}/purchase")]
    public async Task<IActionResult> Purchase(int id, PurchaseRequest q)
    {
        var r = await _p.StartPurchaseAsync(
            U,
            id,
            new(
                q.PromoCode,
                q.IsGift,
                q.RecipientMobile,
                q.GiftMessage,
                q.PaymentMethod));

        return r.Succeeded
            ? Created($"/api/orders/{r.Value!.OrderId}", r.Value)
            : BadRequest(new
            {
                code = r.ErrorCode,
                errors = r.Errors
            });
    }

    [HttpGet("orders/{id:int}")]
    public async Task<IActionResult> Order(int id)
    {
        var x = await _p.GetOrderAsync(U, id);

        return x == null ? NotFound() : Ok(x);
    }


    // ==============================
    // Get Purchase Receipt
    // ==============================

    [HttpGet("my/purchases/{orderId:int:min(1)}/receipt")]
    public async Task<IActionResult> GetPurchaseReceipt(
        int orderId,
        CancellationToken cancellationToken)
    {
        // Get authenticated customer ID

        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out var userId) ||
            userId <= 0)
        {
            return Unauthorized();
        }

        var receipt = await _p.GetPurchaseReceiptAsync(
            userId,
            orderId,
            cancellationToken);

        if (receipt == null)
        {
            return NotFound(new
            {
                code = "receipt_not_found"
            });
        }

        return Ok(receipt);
    }

    // ==============================
    // Customer Purchase History
    // ==============================

    [HttpGet("my/purchases")]
    public async Task<IActionResult> GetPurchaseHistory(
        [FromQuery, Range(1, 10000000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out var userId) ||
            userId <= 0)
        {
            return Unauthorized();
        }

        var result = await _p.GetPurchaseHistoryAsync(
            userId,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    // ==============================
    // Customer Redemption History
    // ==============================

    [HttpGet("my/redemptions")]
    public async Task<IActionResult> GetRedemptionHistory(
        [FromQuery, Range(1, int.MaxValue)]
    int? customerVoucherId = null,

        [FromQuery, Range(1, int.MaxValue)]
    int? purchasedBookId = null,

        [FromQuery, Range(1, 10000000)]
    int page = 1,

        [FromQuery, Range(1, 100)]
    int pageSize = 25,

        CancellationToken cancellationToken = default)
    {
        // Get authenticated customer ID

        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out var userId) ||
            userId <= 0)
        {
            return Unauthorized();
        }

        var result =
            await _p.GetCustomerRedemptionHistoryAsync(
                userId,
                customerVoucherId,
                purchasedBookId,
                page,
                pageSize,
                cancellationToken);

        return Ok(result);
    }

    [HttpGet("my/books")]
    public async Task<IActionResult> Books() =>
        Ok(await _p.GetMyBooksAsync(U));
}