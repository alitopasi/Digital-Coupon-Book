using System.ComponentModel.DataAnnotations;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

public class ReverseRedemptionRequest
{
    [Required]
    [StringLength(500, MinimumLength = 3)]
    public string Reason { get; set; } = "";
}

[ApiController]
[Route("api/admin/orders")]
[Authorize(Policy = "ActiveAdmin")]
public class AdminOrdersController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminOrdersController(AppDbContext db)
    {
        _db = db;
    }

    // ==============================
    // Get Orders
    // ==============================

    [HttpGet]
    public async Task<IActionResult> GetOrders(
        [FromQuery, StringLength(150)] string? search = null,
        [FromQuery] OrderStatus? status = null,
        [FromQuery, Range(1, int.MaxValue)] int? bookId = null,
        [FromQuery] string period = "all",
        [FromQuery, Range(1, 10000000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Orders
            .AsNoTracking()
            .AsQueryable();

        // Total orders before filtering

        var totalOrders = await query
            .CountAsync(cancellationToken);

        // ==============================
        // Filter by status
        // ==============================

        if (status.HasValue)
        {
            if (!Enum.IsDefined(status.Value))
            {
                return BadRequest(new
                {
                    code = "invalid_order_status"
                });
            }

            query = query.Where(order =>
                order.Status == status.Value);
        }

        // ==============================
        // Filter by book
        // ==============================

        if (bookId.HasValue)
        {
            query = query.Where(order =>
                order.BookId == bookId.Value);
        }

        // ==============================
        // Filter by date
        // ==============================

        var timeZone = TimeZoneInfo
            .FindSystemTimeZoneById("Asia/Amman");

        var nowUtc = DateTime.UtcNow;

        var localNow = TimeZoneInfo
            .ConvertTimeFromUtc(nowUtc, timeZone);

        DateTime? startDate = null;

        switch (period.Trim().ToLowerInvariant())
        {
            case "all":
                break;

            case "month":
                startDate = new DateTime(
                    localNow.Year,
                    localNow.Month,
                    1);
                break;

            case "last30days":
                startDate = localNow.Date.AddDays(-29);
                break;

            case "week":
                startDate = localNow.Date.AddDays(
                    -(int)localNow.DayOfWeek);
                break;

            default:
                return BadRequest(new
                {
                    code = "invalid_period"
                });
        }

        if (startDate.HasValue)
        {
            var startUtc = TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(
                    startDate.Value,
                    DateTimeKind.Unspecified),
                timeZone);

            query = query.Where(order =>
                order.CreatedAt >= startUtc &&
                order.CreatedAt <= nowUtc);
        }

        // ==============================
        // Search
        // ==============================

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchText = search
                .Trim()
                .ToLowerInvariant();

            var isOrderId = int.TryParse(
                searchText,
                out var orderId);

            query = query.Where(order =>

                (isOrderId && order.Id == orderId) ||

                order.Buyer.FullName
                    .ToLower()
                    .Contains(searchText) ||

                order.Book.Title
                    .ToLower()
                    .Contains(searchText) ||

                order.Payments.Any(payment =>
                    payment.GatewayReference != null &&
                    payment.GatewayReference
                        .ToLower()
                        .Contains(searchText))
            );
        }

        // ==============================
        // Count matching orders
        // ==============================

        var total = await query
            .CountAsync(cancellationToken);

        // ==============================
        // Get orders with pagination
        // ==============================

        var orders = await query
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(order => new
            {
                order.Id,

                CustomerId = order.BuyerUserId,
                Customer = order.Buyer.FullName,

                order.BookId,
                Book = order.Book.Title,

                order.Subtotal,
                order.DiscountAmount,
                order.Amount,
                order.Currency,

                order.PromoCodeId,

                PromoCode = order.PromoCode != null
                    ? order.PromoCode.Code
                    : null,

                Method = order.PaymentMethod,

                OrderStatus = order.Status,

                Payment = order.Payments
                    .OrderByDescending(p => p.CreatedAt)
                    .ThenByDescending(p => p.Id)
                    .Select(p => new
                    {
                        p.Id,
                        p.GatewayReference,
                        p.Status
                    })
                    .FirstOrDefault(),

                order.IsGift,

                HasUsedVouchers = _db.CustomerVouchers.Any(v =>
                    v.PurchasedBook.OrderId == order.Id &&
                    v.UsesRemaining < v.UsageLimitSnapshot),
                Recipient = order.Gift != null
                    ? order.Gift.RecipientMobile
                    : null,

                ClaimStatus = order.Gift != null
                    ? (GiftStatus?)order.Gift.Status
                    : null,

                order.CreatedAt,
                order.PaidAt
            })
            .ToListAsync(cancellationToken);

        // ==============================
        // Format response
        // ==============================

        var items = orders.Select(order => new
        {
            order.Id,
            order.CustomerId,
            order.Customer,
            order.BookId,
            order.Book,

            order.Subtotal,
            order.DiscountAmount,
            order.Amount,
            order.Currency,

            order.PromoCodeId,
            order.PromoCode,

            order.Method,

            PaymentId = order.Payment?.Id,

            CanRefund =
    order.OrderStatus == OrderStatus.Paid &&
    order.Payment != null &&
    order.Payment.Status == PaymentStatus.Paid &&
    !order.HasUsedVouchers,

            Reference = order.Payment?.GatewayReference,

            PaymentStatus = order.Payment?.Status.ToString(),

            Status = order.OrderStatus.ToString(),

            order.IsGift,

            Recipient = MaskPhoneNumber(order.Recipient),

            ClaimStatus = order.ClaimStatus?.ToString(),

            Date = order.CreatedAt,

            order.PaidAt
        });

        return Ok(new
        {
            totalOrders,
            total,
            page,
            pageSize,

            totalPages = (int)Math.Ceiling(
                (double)total / pageSize),

            items
        });
    }

    // ==============================
    // Get Order Details
    // ==============================

    [HttpGet("{id:int:min(1)}")]
    public async Task<IActionResult> GetOrderDetails(
        int id,
        CancellationToken cancellationToken)
    {
        // Get order information

        var order = await _db.Orders
            .AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => new
            {
                o.Id,
                o.Status,
                o.CreatedAt,
                o.PaidAt,
                o.IsGift,

                // Customer information

                CustomerId = o.BuyerUserId,
                CustomerName = o.Buyer.FullName,
                CustomerPhone = o.Buyer.PhoneNumber,

                // Book information

                o.BookId,
                BookTitle = o.Book.Title,

                // Financial information

                o.Subtotal,
                o.DiscountAmount,
                o.Amount,
                o.Currency,
                o.PaymentMethod,

                // Promo code information

                o.PromoCodeId,

                PromoCode = o.PromoCode != null
                    ? o.PromoCode.Code
                    : null,

                // Gift information

                Gift = o.Gift != null
                    ? new
                    {
                        o.Gift.Id,
                        o.Gift.RecipientMobile,
                        o.Gift.RecipientUserId,
                        o.Gift.Status,
                        o.Gift.SentAt,
                        o.Gift.ClaimedAt
                    }
                    : null,

                // Purchased book information

                PurchasedBook = o.PurchasedBook != null
                    ? new
                    {
                        o.PurchasedBook.Id,
                        o.PurchasedBook.OwnerUserId,
                        o.PurchasedBook.PurchasedAt,
                        o.PurchasedBook.ExpiresAt,
                        o.PurchasedBook.Status
                    }
                    : null
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (order == null)
        {
            return NotFound(new
            {
                code = "order_not_found"
            });
        }

        // ==============================
        // Payment History
        // ==============================

        var payments = await _db.Payments
            .AsNoTracking()
            .Where(payment => payment.OrderId == id)
            .OrderByDescending(payment => payment.CreatedAt)
            .ThenByDescending(payment => payment.Id)
            .Select(payment => new
            {
                payment.Id,
                payment.Provider,
                payment.GatewayReference,
                payment.Amount,
                payment.Method,
                payment.Status,
                payment.Last4,
                payment.CreatedAt,
                payment.PaidAt,
                payment.RefundedAt,
                payment.RefundReason
            })
            .ToListAsync(cancellationToken);

        // ==============================
        // Customer Vouchers
        // ==============================

        var vouchers = await _db.CustomerVouchers
            .AsNoTracking()
            .Where(voucher =>
                voucher.PurchasedBook.OrderId == id)
            .OrderBy(voucher => voucher.Id)
            .Select(voucher => new
            {
                voucher.Id,
                voucher.VoucherId,

                Title = voucher.TitleSnapshot,

                ProviderId = voucher.Voucher.ProviderId,

                ProviderName = voucher.Voucher.Provider.Name,

                UsageLimit = voucher.UsageLimitSnapshot,

                voucher.UsesRemaining,

                FaceValue = voucher.FaceValueSnapshot,

                voucher.Status,
                voucher.ExpiresAt
            })
            .ToListAsync(cancellationToken);

        // ==============================
        // Redemption History
        // ==============================

        var redemptions = await _db.Redemptions
            .AsNoTracking()
            .Where(redemption =>
                redemption.CustomerVoucher
                    .PurchasedBook.OrderId == id)
            .OrderByDescending(redemption =>
                redemption.RedeemedAt)
            .Select(redemption => new
            {
                redemption.Id,

                redemption.CustomerVoucherId,

                VoucherTitle = redemption.CustomerVoucher
                    .TitleSnapshot,

                redemption.ProviderId,

                ProviderName = redemption.Provider.Name,

                redemption.ProviderUserId,

                ScannerUserId = redemption.ScannerUserIdSnapshot,

                ScannerName = redemption.ScannerNameSnapshot
    ?? "Unknown",

                redemption.RedeemedAt,

                FaceValue = redemption.FaceValueSnapshot,

                redemption.BillAmount,

                redemption.Status,

                redemption.ReversedAt,

                redemption.ReversalReason
            })
            .ToListAsync(cancellationToken);

        // ==============================
        // Return Order Details
        // ==============================

        return Ok(new
        {
            order.Id,

            Status = order.Status.ToString(),

            order.CreatedAt,
            order.PaidAt,
            order.IsGift,

            Customer = new
            {
                Id = order.CustomerId,
                Name = order.CustomerName,

                Phone = MaskPhoneNumber(
                    order.CustomerPhone)
            },

            Book = new
            {
                Id = order.BookId,
                Title = order.BookTitle
            },

            Pricing = new
            {
                order.Subtotal,
                order.DiscountAmount,
                order.Amount,
                order.Currency,
                order.PaymentMethod,
                order.PromoCodeId,
                order.PromoCode
            },

            Gift = order.Gift == null
                ? null
                : new
                {
                    order.Gift.Id,

                    RecipientMobile = MaskPhoneNumber(
                        order.Gift.RecipientMobile),

                    order.Gift.RecipientUserId,

                    Status = order.Gift.Status.ToString(),

                    order.Gift.SentAt,
                    order.Gift.ClaimedAt
                },

            order.PurchasedBook,

            Payments = payments,

            Vouchers = vouchers,

            Redemptions = redemptions,

            Summary = new
            {
                TotalVouchers = vouchers.Count,

                TotalUses = redemptions.Count(r =>
                    r.Status == RedemptionStatus.Used),

                TotalReversedUses = redemptions.Count(r =>
                    r.Status == RedemptionStatus.Reversed),

                TotalRemainingUses = vouchers.Sum(v =>
                    v.UsesRemaining)
            }
        });
    }

    // ==============================
    // Reverse Voucher Redemption
    // ==============================

    [HttpPost("{orderId:int:min(1)}/redemptions/{redemptionId:int:min(1)}/reverse")]
    public async Task<IActionResult> ReverseRedemption(
        int orderId,
        int redemptionId,
        [FromBody] ReverseRedemptionRequest request,
        CancellationToken cancellationToken)
    {
        // Get authenticated admin ID

        if (!int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out var adminId))
        {
            return Forbid();
        }

        var reason = request.Reason?.Trim();

        if (string.IsNullOrWhiteSpace(reason) ||
            reason.Length < 3)
        {
            return BadRequest(new
            {
                code = "reversal_reason_required"
            });
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        // Lock redemption record

        var redemptionRows = await _db.Redemptions
            .FromSqlInterpolated(
                $"SELECT * FROM \"Redemptions\" WHERE \"Id\" = {redemptionId} FOR UPDATE")
            .AsTracking()
            .ToListAsync(cancellationToken);

        var redemption = redemptionRows.SingleOrDefault();

        if (redemption == null)
        {
            return NotFound(new
            {
                code = "redemption_not_found"
            });
        }

        // Lock customer voucher

        var voucherRows = await _db.CustomerVouchers
            .FromSqlInterpolated(
                $"SELECT * FROM \"CustomerVouchers\" WHERE \"Id\" = {redemption.CustomerVoucherId} FOR UPDATE")
            .AsTracking()
            .ToListAsync(cancellationToken);

        var voucher = voucherRows.SingleOrDefault();

        if (voucher == null)
        {
            return NotFound(new
            {
                code = "customer_voucher_not_found"
            });
        }

        // Check order ownership and payment status

        var purchasedBook = await _db.PurchasedBooks
            .AsNoTracking()
            .Where(book =>
                book.Id == voucher.PurchasedBookId &&
                book.OrderId == orderId)
            .Select(book => new
            {
                book.Id,
                book.Status,
                book.ExpiresAt,
                book.OwnerUserId,

                OrderStatus = book.Order.Status
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (purchasedBook == null)
        {
            return NotFound(new
            {
                code = "redemption_not_found_for_order"
            });
        }

        // Prevent duplicate reversal

        if (redemption.Status == RedemptionStatus.Reversed)
        {
            return Conflict(new
            {
                code = "redemption_already_reversed"
            });
        }

        if (redemption.Status != RedemptionStatus.Used)
        {
            return Conflict(new
            {
                code = "invalid_redemption_status"
            });
        }

        // Prevent reversal for unpaid or refunded orders

        if (purchasedBook.OrderStatus != OrderStatus.Paid ||
            purchasedBook.Status == PurchasedBookStatus.Refunded)
        {
            return Conflict(new
            {
                code = "order_not_eligible_for_reversal"
            });
        }

        // Validate remaining uses

        if (voucher.UsesRemaining < 0 ||
            voucher.UsesRemaining >= voucher.UsageLimitSnapshot)
        {
            return Conflict(new
            {
                code = "invalid_voucher_usage_count"
            });
        }

        var now = DateTime.UtcNow;

        var previousUsesRemaining = voucher.UsesRemaining;

        // Restore one use

        voucher.UsesRemaining++;

        // Update voucher status

        if (voucher.ExpiresAt <= now ||
            purchasedBook.ExpiresAt <= now ||
            purchasedBook.Status != PurchasedBookStatus.Active)
        {
            voucher.Status = CustomerVoucherStatus.Expired;
        }
        else if (voucher.UsesRemaining ==
                 voucher.UsageLimitSnapshot)
        {
            voucher.Status = CustomerVoucherStatus.Available;
        }
        else
        {
            voucher.Status = CustomerVoucherStatus.PartlyUsed;
        }

        // Update redemption record

        redemption.Status = RedemptionStatus.Reversed;

        redemption.ReversedAt = now;

        redemption.ReversalReason = reason;

        // Admin identity is stored in ActivityLogs.AdminId

        // Record admin activity

        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = adminId,
            ActorType = ActorType.Admin,
            AdminId = adminId,

            Action = "REVERSE_REDEMPTION",

            EntityType = "Redemption",

            EntityId = redemption.Id.ToString(),

            Result = "SUCCESS",

            Reason = reason,

            MetadataJson =
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    orderId,

                    redemptionId = redemption.Id,

                    customerVoucherId = voucher.Id,

                    customerId = purchasedBook.OwnerUserId,

                    previousUsesRemaining,

                    newUsesRemaining = voucher.UsesRemaining,

                    faceValue = redemption.FaceValueSnapshot
                }),

            Ip = HttpContext.Connection
                .RemoteIpAddress?.ToString(),

            CreatedAt = now
        });

        // Save all changes

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            message = "Redemption reversed successfully",

            orderId,

            redemptionId = redemption.Id,

            customerVoucherId = voucher.Id,

            previousUsesRemaining,

            usesRemaining = voucher.UsesRemaining,

            voucherStatus = voucher.Status.ToString(),

            redemptionStatus = redemption.Status.ToString(),

            reversedAt = redemption.ReversedAt,

            reversedByAdminId = adminId,

            reason
        });
    }

    // ==============================
    // Mask Recipient Phone Number
    // ==============================

    private static string? MaskPhoneNumber(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return null;

        if (phone.Length < 8)
            return "****";

        return phone[..3] + "****" + phone[^3..];
    }
}