using System.ComponentModel.DataAnnotations;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

public class UpdateCustomerStatusRequest
{
    [Required]
    public bool? IsBlocked { get; set; }
}

[ApiController]
[Route("api/admin/customers")]
[Authorize(Policy = "ActiveAdmin")]
public class AdminCustomersController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminCustomersController(AppDbContext db)
    {
        _db = db;
    }

    // ==============================
    // Get Customers
    // ==============================

    [HttpGet]
    public async Task<IActionResult> GetCustomers(
        [FromQuery, StringLength(150)] string? search = null,
        [FromQuery, Range(1, 10000000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Users
            .AsNoTracking()
            .Where(user => user.IsCustomer);

        // Search by name or phone number

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchText = search.Trim().ToLowerInvariant();

            var digits = new string(
                searchText.Where(char.IsDigit).ToArray());

            if (digits.StartsWith("00962"))
                digits = digits[2..];

            if (digits.StartsWith("9627"))
                digits = digits[3..];

            if (digits.StartsWith("07"))
                digits = digits[1..];

            var isPhoneSearch =
                digits.Length > 0 &&
                searchText.All(c =>
                    char.IsDigit(c) || "+- ()".Contains(c));

            query = query.Where(user =>
                user.FullName.ToLower().Contains(searchText) ||
                (isPhoneSearch &&
                 user.PhoneNumber != null &&
                 user.PhoneNumber.Contains(digits)));
        }

        // Total matching customers

        var total = await query.CountAsync(cancellationToken);

        // Get customers with statistics

        var customers = await query
            .OrderByDescending(user => user.CreatedAt)
            .ThenByDescending(user => user.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new
            {
                user.Id,
                user.FullName,
                user.PhoneNumber,
                user.CreatedAt,
                user.Status,

                Books = _db.PurchasedBooks.Count(book =>
                    book.OwnerUserId == user.Id &&
                    (book.Status == PurchasedBookStatus.Active ||
                     book.Status == PurchasedBookStatus.Expired)),

                Uses = _db.Redemptions.Count(redemption =>
                    redemption.Status == RedemptionStatus.Used &&
                    redemption.CustomerVoucher
                        .PurchasedBook.OwnerUserId == user.Id),

                Gifts = _db.Gifts.Count(gift =>
                    gift.Order.Status == OrderStatus.Paid &&
                    (gift.SenderUserId == user.Id ||
                     gift.RecipientUserId == user.Id)),

                IsProvider = user.ProviderAccounts.Any(provider =>
                    provider.Status == AccountStatus.Active)
            })
            .ToListAsync(cancellationToken);

        var items = customers.Select(customer => new
        {
            customer.Id,
            Name = customer.FullName,
            Phone = MaskPhoneNumber(customer.PhoneNumber),
            customer.Books,
            customer.Uses,
            customer.Gifts,
            Joined = customer.CreatedAt,
            Status = customer.Status.ToString(),
            customer.IsProvider
        });

        return Ok(new
        {
            total,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(
                (double)total / pageSize),
            items
        });
    }

    // ==============================
    // Get Customer Details
    // ==============================

    [HttpGet("{id:int:min(1)}")]
    public async Task<IActionResult> GetCustomerDetails(
        int id,
        CancellationToken cancellationToken)
    {
        var customer = await _db.Users
            .AsNoTracking()
            .Where(user => user.Id == id && user.IsCustomer)
            .Select(user => new
            {
                user.Id,
                user.FullName,
                user.PhoneNumber,
                user.CreatedAt,
                user.Status
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (customer == null)
        {
            return NotFound(new
            {
                code = "customer_not_found"
            });
        }

        // Customer Books

        var books = await _db.PurchasedBooks
            .AsNoTracking()
            .Where(book =>
                book.OwnerUserId == id &&
                (book.Status == PurchasedBookStatus.Active ||
                 book.Status == PurchasedBookStatus.Expired))
            .OrderByDescending(book => book.PurchasedAt)
            .Select(book => new
            {
                book.Id,
                Title = book.BookTitleSnapshot,
                book.PurchasedAt,
                book.ExpiresAt,
                book.Status
            })
            .ToListAsync(cancellationToken);

        // Customer Vouchers

        var vouchers = await _db.CustomerVouchers
            .AsNoTracking()
            .Where(voucher =>
                voucher.PurchasedBook.OwnerUserId == id &&
                (voucher.PurchasedBook.Status ==
                    PurchasedBookStatus.Active ||
                 voucher.PurchasedBook.Status ==
                    PurchasedBookStatus.Expired))
            .OrderByDescending(voucher => voucher.CreatedAt)
            .Select(voucher => new
            {
                voucher.Id,
                voucher.PurchasedBookId,
                Title = voucher.TitleSnapshot,
                voucher.UsesRemaining,
                UsageLimit = voucher.UsageLimitSnapshot,
                voucher.Status,
                voucher.ExpiresAt
            })
            .ToListAsync(cancellationToken);

        // Customer Redemptions

        var uses = await _db.Redemptions
            .AsNoTracking()
            .Where(redemption =>
                redemption.CustomerVoucher
                    .PurchasedBook.OwnerUserId == id &&
                redemption.Status == RedemptionStatus.Used)
            .OrderByDescending(redemption =>
                redemption.RedeemedAt)
            .Select(redemption => new
            {
                redemption.Id,
                redemption.CustomerVoucherId,
                Title = redemption.CustomerVoucher.TitleSnapshot,
                Provider = redemption.Provider.Name,
                redemption.RedeemedAt,
                redemption.FaceValueSnapshot
            })
            .ToListAsync(cancellationToken);

        // Customer Gifts

        var gifts = await _db.Gifts
            .AsNoTracking()
            .Where(gift =>
                gift.Order.Status == OrderStatus.Paid &&
                (gift.SenderUserId == id ||
                 gift.RecipientUserId == id))
            .OrderByDescending(gift => gift.SentAt)
            .Select(gift => new
            {
                gift.Id,
                Title = gift.Order.Book.Title,
                gift.Status,
                gift.SentAt,
                gift.ClaimedAt,
                Direction = gift.SenderUserId == id
                    ? "sent"
                    : "received"
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            customer.Id,
            Name = customer.FullName,
            Phone = MaskPhoneNumber(customer.PhoneNumber),
            Joined = customer.CreatedAt,
            Status = customer.Status.ToString(),

            Details = new
            {
                Books = books,
                Vouchers = vouchers,
                Uses = uses,
                Gifts = gifts
            }
        });
    }

    // ==============================
    // Block / Unblock Customer
    // ==============================

    [HttpPatch("{id:int:min(1)}/status")]
    public async Task<IActionResult> UpdateCustomerStatus(
        int id,
        [FromBody] UpdateCustomerStatusRequest request,
        CancellationToken cancellationToken)
    {
        // Get authenticated admin ID

        if (!int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out var adminId))
        {
            return Forbid();
        }

        if (request.IsBlocked is not bool isBlocked)
        {
            return BadRequest(new
            {
                code = "is_blocked_required"
            });
        }

        var newStatus = isBlocked
            ? UserStatus.Blocked
            : UserStatus.Active;

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        // Lock customer row to prevent concurrent changes

        var users = await _db.Users
            .FromSqlInterpolated(
                $"SELECT * FROM \"Users\" WHERE \"Id\" = {id} FOR UPDATE")
            .AsTracking()
            .ToListAsync(cancellationToken);

        var customer = users.SingleOrDefault();

        if (customer == null || !customer.IsCustomer)
        {
            return NotFound(new
            {
                code = "customer_not_found"
            });
        }

        // Prevent duplicate status changes

        if (customer.Status == newStatus)
        {
            await transaction.CommitAsync(cancellationToken);

            return Ok(new
            {
                message = "Customer status is already set",
                id = customer.Id,
                status = customer.Status.ToString(),
                changed = false
            });
        }

        var previousStatus = customer.Status;

        // Update customer status

        customer.Status = newStatus;

        // Record admin activity

        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = adminId,
            ActorType = ActorType.Admin,
            AdminId = adminId,

            Action = isBlocked
                ? "BLOCK_CUSTOMER"
                : "UNBLOCK_CUSTOMER",

            EntityType = "User",
            EntityId = customer.Id.ToString(),

            Result = "SUCCESS",

            MetadataJson =
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    previousStatus = previousStatus.ToString(),
                    newStatus = newStatus.ToString()
                }),

            Ip = HttpContext.Connection
                .RemoteIpAddress?.ToString(),

            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            message = isBlocked
                ? "Customer blocked successfully"
                : "Customer unblocked successfully",

            id = customer.Id,
            name = customer.FullName,
            status = customer.Status.ToString(),
            changed = true
        });
    }

    // ==============================
    // Mask Customer Phone Number
    // ==============================

    private static string MaskPhoneNumber(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return string.Empty;

        if (phone.Length < 8)
            return "****";

        return phone[..3] + "****" + phone[^3..];
    }
}