using System.ComponentModel.DataAnnotations;
using CouponBook.Business.Sales;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Text.Json;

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

public sealed class UpdatePromoCodeRequest
{
    [Required, StringLength(50)]
    public required string Code { get; set; }

    public required PromoDiscountType DiscountType { get; set; }

    [Range(0.001, 1000000)]
    public required decimal DiscountValue { get; set; }

    public required DateTime ValidFrom { get; set; }

    public required DateTime ValidTo { get; set; }

    [Range(1, int.MaxValue)]
    public required int TotalUsageLimit { get; set; }

    [Range(1, int.MaxValue)]
    public required int PerCustomerLimit { get; set; }

    [Required]
    public required List<int> BookIds { get; set; }
}

public record RefundPaymentRequest(
    [Required, StringLength(100)] string Reason);

[ApiController]
[Route("api/admin/sales")]
[Authorize(Policy = "ActiveAdmin")]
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
    public async Task<IActionResult> GetPromoCodes(
     CancellationToken cancellationToken)
    {
        var reservationStart = DateTime.UtcNow
            .AddMinutes(-PromoCodeSettings.ReservationMinutes);

        // Get paid orders and active reservations
        var statistics = await _db.Orders
            .AsNoTracking()
            .Where(o =>
                o.PromoCodeId.HasValue &&
                (
                    o.Status == OrderStatus.Paid ||

                    (o.Status == OrderStatus.Pending &&
                     o.CreatedAt > reservationStart)
                ))
            .GroupBy(o => o.PromoCodeId!.Value)
            .Select(g => new
            {
                PromoCodeId = g.Key,

                UsageCount = g.Count(o =>
                    o.Status == OrderStatus.Paid),

                ReservedCount = g.Count(o =>
                    o.Status == OrderStatus.Pending),

                TotalDiscountGiven = g.Sum(o =>
                    o.Status == OrderStatus.Paid
                        ? o.DiscountAmount
                        : 0m)
            })
            .ToDictionaryAsync(
                x => x.PromoCodeId,
                cancellationToken);

        // Get promo codes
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

                BookIds = x.Books
                    .Select(b => b.BookId)
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var result = promos.Select(p =>
        {
            statistics.TryGetValue(p.Id, out var stats);

            var usageCount =
                stats?.UsageCount ?? 0;

            var reservedCount =
                stats?.ReservedCount ?? 0;

            var totalDiscountGiven =
                stats?.TotalDiscountGiven ?? 0m;

            var remainingUses = Math.Max(
                0,
                p.TotalUsageLimit - usageCount);

            var availableUses = Math.Max(
                0,
                p.TotalUsageLimit -
                usageCount -
                reservedCount);

            return new
            {
                p.Id,
                p.Code,
                p.DiscountType,
                p.DiscountValue,
                p.ValidFrom,
                p.ValidTo,
                p.TotalUsageLimit,
                p.PerCustomerLimit,
                p.IsActive,
                p.BookIds,

                UsageCount = usageCount,

                ReservedCount = reservedCount,

                RemainingUses = remainingUses,

                AvailableUses = availableUses,

                TotalDiscountGiven = totalDiscountGiven
            };
        }).ToList();

        return Ok(result);
    }

    [HttpPost("promo-codes")]
    public async Task<IActionResult> CreatePromoCode(
     CreatePromoCodeRequest request,
     CancellationToken cancellationToken)
    {
        // Get current admin ID
        if (!int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out var adminId))
        {
            return Forbid();
        }

        // Normalize promo code
        var normalizedCode = request.Code
            .Trim()
            .ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(normalizedCode))
        {
            return BadRequest(new
            {
                code = "invalid_promo_code"
            });
        }

        // Validate UTC dates
        if (request.ValidFrom.Kind != DateTimeKind.Utc ||
            request.ValidTo.Kind != DateTimeKind.Utc)
        {
            return BadRequest(new
            {
                code = "utc_dates_required"
            });
        }

        // Validate date range
        if (request.ValidTo <= request.ValidFrom)
        {
            return BadRequest(new
            {
                code = "invalid_date_range"
            });
        }

        // Validate discount type
        if (!Enum.IsDefined(request.DiscountType))
        {
            return BadRequest(new
            {
                code = "invalid_discount_type"
            });
        }

        // Validate discount value
        if (request.DiscountValue <= 0 ||
            decimal.Round(request.DiscountValue, 3)
                != request.DiscountValue)
        {
            return BadRequest(new
            {
                code = "invalid_discount_value"
            });
        }

        // Validate percentage
        if (request.DiscountType ==
            PromoDiscountType.Percentage &&
            request.DiscountValue >= 100)
        {
            return BadRequest(new
            {
                code = "invalid_percentage"
            });
        }

        // Validate usage limits
        if (request.PerCustomerLimit >
            request.TotalUsageLimit)
        {
            return BadRequest(new
            {
                code = "invalid_usage_limits"
            });
        }

        // Check duplicate promo code
        var exists = await _db.PromoCodes
            .AnyAsync(
                x => x.Code.ToUpper() == normalizedCode,
                cancellationToken);

        if (exists)
        {
            return Conflict(new
            {
                code = "promo_code_exists"
            });
        }

        // Remove duplicate book IDs
        var bookIds = request.BookIds?
            .Distinct()
            .ToList() ?? new List<int>();

        // Validate selected books
        if (bookIds.Count > 0)
        {
            var existingBooksCount = await _db.Books
                .CountAsync(
                    b => bookIds.Contains(b.Id),
                    cancellationToken);

            if (existingBooksCount != bookIds.Count)
            {
                return BadRequest(new
                {
                    code = "invalid_book_ids"
                });
            }
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            // Create promo code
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

            // Assign selected books
            if (bookIds.Count > 0)
            {
                promo.Books = bookIds
                    .Select(bookId => new PromoCodeBook
                    {
                        BookId = bookId
                    })
                    .ToList();
            }

            _db.PromoCodes.Add(promo);

            await _db.SaveChangesAsync(cancellationToken);

            // Record admin activity
            _db.ActivityLogs.Add(new ActivityLog
            {
                ActorId = adminId,

                ActorType = ActorType.Admin,

                AdminId = adminId,

                Action = "CREATE_PROMO_CODE",

                EntityType = "PromoCode",

                EntityId = promo.Id.ToString(),

                Result = "SUCCESS",

                MetadataJson = JsonSerializer.Serialize(
                    new
                    {
                        promo.Code,
                        promo.DiscountType,
                        promo.DiscountValue,
                        promo.ValidFrom,
                        promo.ValidTo,
                        promo.TotalUsageLimit,
                        promo.PerCustomerLimit,
                        promo.IsActive,
                        BookIds = bookIds
                    }),

                Ip = HttpContext.Connection
                    .RemoteIpAddress?.ToString(),

                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return StatusCode(
                StatusCodes.Status201Created,
                new
                {
                    id = promo.Id,
                    code = promo.Code,

                    message = "Promo code created successfully"
                });
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pg
                && pg.SqlState ==
                   PostgresErrorCodes.UniqueViolation
                && pg.ConstraintName == "IX_PromoCodes_Code")
        {
            return Conflict(new
            {
                code = "promo_code_exists"
            });
        }
    }
    [HttpPut("promo-codes/{id:int}")]
    public async Task<IActionResult> UpdatePromoCode(
        int id,
        UpdatePromoCodeRequest request,
        CancellationToken cancellationToken)
    {
        // Get current admin ID
        if (!int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out var adminId))
        {
            return Forbid();
        }

        // Normalize promo code
        var normalizedCode = request.Code
            .Trim()
            .ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(normalizedCode))
        {
            return BadRequest(new
            {
                code = "invalid_promo_code"
            });
        }

        // Validate dates
        if (request.ValidFrom.Kind != DateTimeKind.Utc ||
            request.ValidTo.Kind != DateTimeKind.Utc)
        {
            return BadRequest(new
            {
                code = "utc_dates_required"
            });
        }

        if (request.ValidTo <= request.ValidFrom)
        {
            return BadRequest(new
            {
                code = "invalid_date_range"
            });
        }

        // Validate discount type
        if (!Enum.IsDefined(request.DiscountType))
        {
            return BadRequest(new
            {
                code = "invalid_discount_type"
            });
        }

        // Validate discount value
        if (request.DiscountValue <= 0 ||
            decimal.Round(request.DiscountValue, 3)
                != request.DiscountValue)
        {
            return BadRequest(new
            {
                code = "invalid_discount_value"
            });
        }

        // Percentage must be less than 100%
        if (request.DiscountType ==
            PromoDiscountType.Percentage &&
            request.DiscountValue >= 100)
        {
            return BadRequest(new
            {
                code = "invalid_percentage"
            });
        }

        // Validate usage limits
        if (request.PerCustomerLimit >
            request.TotalUsageLimit)
        {
            return BadRequest(new
            {
                code = "invalid_usage_limits"
            });
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            // Lock promo code during update
            var promos = await _db.PromoCodes
                .FromSqlInterpolated(
                    $"SELECT * FROM \"PromoCodes\" WHERE \"Id\" = {id} FOR UPDATE")
                .ToListAsync(cancellationToken);

            var promo = promos.SingleOrDefault();

            if (promo == null)
            {
                return NotFound(new
                {
                    code = "promo_not_found"
                });
            }

            // Load associated books
            await _db.Entry(promo)
                .Collection(p => p.Books)
                .LoadAsync(cancellationToken);

            // Check duplicate code
            var codeExists = await _db.PromoCodes
                .AnyAsync(
                    p => p.Id != id &&
                         p.Code.ToUpper() == normalizedCode,
                    cancellationToken);

            if (codeExists)
            {
                return Conflict(new
                {
                    code = "promo_code_exists"
                });
            }

            var reservationStart = DateTime.UtcNow.AddMinutes(-PromoCodeSettings.ReservationMinutes);

            var paidOrders = _db.Orders
                .AsNoTracking()
                .Where(o =>
                    o.PromoCodeId == id &&
                    (
                        o.Status == OrderStatus.Paid ||

                        (o.Status == OrderStatus.Pending &&
                         o.CreatedAt > reservationStart)
                    ));

            var totalUsed = await paidOrders
                .CountAsync(cancellationToken);

            // Prevent reducing the limit below actual usage
            if (request.TotalUsageLimit < totalUsed)
            {
                return BadRequest(new
                {
                    code = "total_limit_below_usage",
                    currentUsage = totalUsed
                });
            }

            // Get highest usage by a single customer
            var maxCustomerUsage = await paidOrders
                .GroupBy(o => o.BuyerUserId)
                .Select(g => g.Count())
                .OrderByDescending(count => count)
                .FirstOrDefaultAsync(cancellationToken);

            if (request.PerCustomerLimit < maxCustomerUsage)
            {
                return BadRequest(new
                {
                    code = "customer_limit_below_usage",
                    currentMaxUsage = maxCustomerUsage
                });
            }

            // Remove duplicate book IDs
            var bookIds = request.BookIds
                .Distinct()
                .ToList();

            // Validate selected books
            if (bookIds.Count > 0)
            {
                var existingBooksCount = await _db.Books
                    .CountAsync(
                        b => bookIds.Contains(b.Id),
                        cancellationToken);

                if (existingBooksCount != bookIds.Count)
                {
                    return BadRequest(new
                    {
                        code = "invalid_book_ids"
                    });
                }
            }

            // Save previous values for audit log
            var oldValues = new
            {
                promo.Code,
                promo.DiscountType,
                promo.DiscountValue,
                promo.ValidFrom,
                promo.ValidTo,
                promo.TotalUsageLimit,
                promo.PerCustomerLimit,

                BookIds = promo.Books
                    .Select(b => b.BookId)
                    .ToList()
            };

            // Update promo code
            promo.Code = normalizedCode;

            promo.DiscountType = request.DiscountType;

            promo.DiscountValue = request.DiscountValue;

            promo.ValidFrom = request.ValidFrom;

            promo.ValidTo = request.ValidTo;

            promo.TotalUsageLimit = request.TotalUsageLimit;

            promo.PerCustomerLimit = request.PerCustomerLimit;

            // Remove books that are no longer selected
            var booksToRemove = promo.Books
                .Where(b => !bookIds.Contains(b.BookId))
                .ToList();

            _db.PromoCodeBooks.RemoveRange(booksToRemove);

            // Add newly selected books
            var existingBookIds = promo.Books
                .Select(b => b.BookId)
                .ToHashSet();

            foreach (var bookId in bookIds)
            {
                if (!existingBookIds.Contains(bookId))
                {
                    _db.PromoCodeBooks.Add(
                        new PromoCodeBook
                        {
                            PromoCodeId = promo.Id,
                            BookId = bookId
                        });
                }
            }

            // Save new values for audit log
            var newValues = new
            {
                promo.Code,
                promo.DiscountType,
                promo.DiscountValue,
                promo.ValidFrom,
                promo.ValidTo,
                promo.TotalUsageLimit,
                promo.PerCustomerLimit,
                BookIds = bookIds
            };

            // Record admin activity
            _db.ActivityLogs.Add(new ActivityLog
            {
                ActorId = adminId,

                ActorType = ActorType.Admin,

                AdminId = adminId,

                Action = "UPDATE_PROMO_CODE",

                EntityType = "PromoCode",

                EntityId = promo.Id.ToString(),

                Result = "SUCCESS",

                MetadataJson = JsonSerializer.Serialize(
                    new
                    {
                        Before = oldValues,
                        After = newValues
                    }),

                Ip = HttpContext.Connection
                    .RemoteIpAddress?.ToString(),

                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return Ok(new
            {
                message = "Promo code updated successfully",

                promoCode = new
                {
                    promo.Id,
                    promo.Code,
                    promo.DiscountType,
                    promo.DiscountValue,
                    promo.ValidFrom,
                    promo.ValidTo,
                    promo.TotalUsageLimit,
                    promo.PerCustomerLimit,
                    promo.IsActive,
                    BookIds = bookIds
                }
            });
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pg
                && pg.SqlState ==
                   PostgresErrorCodes.UniqueViolation
                && pg.ConstraintName == "IX_PromoCodes_Code")
        {
            return Conflict(new
            {
                code = "promo_code_exists"
            });
        }
    }

    [HttpPatch("promo-codes/{id:int}/status")]
    public async Task<IActionResult> SetPromoCodeStatus(
    int id,
    TogglePromoCodeRequest request,
    CancellationToken cancellationToken)
    {
        // Get current admin ID
        if (!int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out var adminId))
        {
            return Forbid();
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        // Lock promo code during status change
        var promos = await _db.PromoCodes
            .FromSqlInterpolated(
                $"SELECT * FROM \"PromoCodes\" WHERE \"Id\" = {id} FOR UPDATE")
            .ToListAsync(cancellationToken);

        var promo = promos.SingleOrDefault();

        // Check promo code existence
        if (promo == null)
        {
            return NotFound(new
            {
                code = "promo_not_found"
            });
        }

        // Avoid unnecessary updates
        if (promo.IsActive == request.IsActive)
        {
            return Ok(new
            {
                promo.Id,
                promo.Code,
                promo.IsActive,

                message = "Promo code status is unchanged"
            });
        }

        var previousStatus = promo.IsActive;

        // Update status
        promo.IsActive = request.IsActive;

        // Determine activity type
        var action = request.IsActive
            ? "ACTIVATE_PROMO_CODE"
            : "DEACTIVATE_PROMO_CODE";

        // Record admin activity
        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = adminId,

            ActorType = ActorType.Admin,

            AdminId = adminId,

            Action = action,

            EntityType = "PromoCode",

            EntityId = promo.Id.ToString(),

            Result = "SUCCESS",

            MetadataJson = JsonSerializer.Serialize(
                new
                {
                    promo.Code,

                    PreviousStatus = previousStatus,

                    NewStatus = promo.IsActive
                }),

            Ip = HttpContext.Connection
                .RemoteIpAddress?.ToString(),

            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            promo.Id,
            promo.Code,
            promo.IsActive,

            message = promo.IsActive
                ? "Promo code activated successfully"
                : "Promo code deactivated successfully"
        });
    }

    [HttpPost("payments/{paymentId:int}/refund")]
    public async Task<IActionResult> RefundPayment(
        int paymentId,
        RefundPaymentRequest request,
        CancellationToken cancellationToken)
    {


        if (!int.TryParse(
    User.FindFirst("admin_id")?.Value,
    out var adminId))
        {
            return Forbid();
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _purchases.RefundPaymentAsync(paymentId, request.Reason, adminId, ip);

        if (!result.Succeeded)
            return BadRequest(new { code = result.ErrorCode, errors = result.Errors });

        return Ok(new { status = result.Value });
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