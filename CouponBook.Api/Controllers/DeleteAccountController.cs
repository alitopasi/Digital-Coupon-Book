using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

public sealed record ConfirmDeleteAccountRequest(
    [Required, RegularExpression("^[0-9]{6}$")]
    string Code);

[ApiController]
[Route("api/me/delete-account")]
[Authorize(Roles = "Customer")]
[EnableRateLimiting("auth")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public class DeleteAccountController : ControllerBase
{
    private readonly AppDbContext _db;

    private readonly IWebHostEnvironment _environment;

    private readonly PasswordHasher<OtpCode> _otpHasher
        = new PasswordHasher<OtpCode>();

    public DeleteAccountController(
        AppDbContext db,
        IWebHostEnvironment environment)
    {
        _db = db;
        _environment = environment;
    }

    // ==========================================
    // LOCAL DEVELOPMENT ONLY
    // ==========================================

    private bool LocalDebug =>
        _environment.IsDevelopment() &&
        System.Diagnostics.Debugger.IsAttached &&
        HttpContext.Connection.RemoteIpAddress is { } ip &&
        System.Net.IPAddress.IsLoopback(
            ip.IsIPv4MappedToIPv6
                ? ip.MapToIPv4()
                : ip);

    // ==========================================
    // 1. REQUEST DELETE ACCOUNT OTP
    // ==========================================

    [HttpPost("request")]
    public async Task<IActionResult> RequestDelete(
        CancellationToken ct)
    {
        if (!LocalDebug)
            return NotFound();

        if (!TryGetUserId(out var userId))
            return Unauthorized();

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        var user = await LockUserAsync(userId, ct);

        if (user is null ||
            !user.IsCustomer ||
            user.IsAdmin ||
            user.DeletedAt.HasValue ||
            user.Status != UserStatus.Active)
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(user.PhoneNumber) ||
            !user.PhoneNumberConfirmed)
        {
            return BadRequest(new
            {
                code = "confirmed_phone_required"
            });
        }

        // Prevent deleting provider-linked accounts
        var hasProviderAccount = await _db.ProviderUsers
            .AnyAsync(x => x.UserId == userId, ct);

        if (hasProviderAccount)
        {
            return Conflict(new
            {
                code = "account_linked_to_provider"
            });
        }

        // Prevent deletion during pending payments
        var hasPendingPayment = await _db.Orders
            .AnyAsync(order =>
                order.BuyerUserId == userId &&
                (
                    order.Status == OrderStatus.Pending ||
                    order.Payments.Any(payment =>
                        payment.Status == PaymentStatus.Pending)
                ),
                ct);

        if (hasPendingPayment)
        {
            return Conflict(new
            {
                code = "account_has_pending_payment",
                message = "Cannot delete account while payment is pending."
            });
        }

        // Check incoming pending gifts
        var mobile = CouponBook.Business.Auth.AdminActivation
            .NormalizeMobile(user.PhoneNumber!);

        var localMobile = mobile.StartsWith("+9627")
            ? "0" + mobile[4..]
            : mobile;

        var internationalMobile = mobile.TrimStart('+');

        var giftCheckTime = DateTime.UtcNow;

        var hasPendingGift = await _db.Gifts
            .AnyAsync(g =>
                g.Status == GiftStatus.Sent &&
                g.RecipientUserId == null &&
                (
                    g.RecipientMobile == mobile ||
                    g.RecipientMobile == localMobile ||
                    g.RecipientMobile == internationalMobile ||
                    g.RecipientMobile == user.PhoneNumber
                ) &&
                (
                    g.Order.Status == OrderStatus.Pending ||
                    (
                        g.Order.Status == OrderStatus.Paid &&
                        g.Order.PurchasedBook != null &&
                        g.Order.PurchasedBook.OwnerUserId == null &&
                        g.Order.PurchasedBook.Status ==
                            PurchasedBookStatus.Active &&
                        g.Order.PurchasedBook.ExpiresAt > giftCheckTime
                    )
                ),
                ct);

        if (hasPendingGift)
        {
            return Conflict(new
            {
                code = "account_has_pending_gifts",
                message = "You have pending incoming gifts."
            });
        }

        var now = DateTime.UtcNow;

        var otpKey = GetDeleteOtpKey(userId);

        var windowStart = now.AddMinutes(-10);

        var recentRequests = await _db.OtpCodes
            .Where(x =>
                x.MobileNumber == otpKey &&
                x.CreatedAt > windowStart)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(ct);

        if (recentRequests.Count >= 5 ||
            recentRequests.Sum(x => x.Attempts) >= 5)
        {
            return StatusCode(429, new
            {
                code = "too_many_delete_requests"
            });
        }

        var lastRequest = recentRequests.FirstOrDefault();

        if (lastRequest is not null &&
            lastRequest.CreatedAt.AddSeconds(60) > now)
        {
            return StatusCode(429, new
            {
                code = "please_wait_before_requesting_otp"
            });
        }

        // Invalidate previous deletion codes
        await _db.OtpCodes
            .Where(x =>
                x.MobileNumber == otpKey &&
                x.UsedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.UsedAt,
                    (DateTime?)now),
                ct);

        // Generate six-digit OTP
        var code = RandomNumberGenerator
            .GetInt32(100000, 1000000)
            .ToString();

        var otp = new OtpCode
        {
            MobileNumber = otpKey,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(5),
            Attempts = 0
        };

        otp.CodeHash = _otpHasher.HashPassword(
            otp,
            BuildOtpValue(user, code));

        _db.OtpCodes.Add(otp);

        await _db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        // Inspect OTP locally using Visual Studio
        if (LocalDebug)
        {
            System.Diagnostics.Debugger.Break();
        }

        GC.KeepAlive(code);

        return Accepted(new
        {
            status = "accepted",
            expiresIn = 300
        });
    }

    // ==========================================
    // 2. CONFIRM DELETE ACCOUNT
    // ==========================================

    [HttpPost("confirm")]
    public async Task<IActionResult> ConfirmDelete(
        ConfirmDeleteAccountRequest input,
        CancellationToken ct)
    {
        if (!LocalDebug)
            return NotFound();

        if (!TryGetUserId(out var userId))
            return Unauthorized();

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        var user = await LockUserAsync(userId, ct);

        if (user is null ||
            !user.IsCustomer ||
            user.IsAdmin ||
            user.DeletedAt.HasValue ||
            user.Status != UserStatus.Active)
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(user.PhoneNumber) ||
            !user.PhoneNumberConfirmed)
        {
            return BadRequest(new
            {
                code = "confirmed_phone_required"
            });
        }

        var hasProviderAccount = await _db.ProviderUsers
            .AnyAsync(x => x.UserId == userId, ct);

        if (hasProviderAccount)
        {
            return Conflict(new
            {
                code = "account_linked_to_provider"
            });
        }

        // Prevent deletion during pending payments
        var hasPendingPayment = await _db.Orders
            .AnyAsync(order =>
                order.BuyerUserId == userId &&
                (
                    order.Status == OrderStatus.Pending ||
                    order.Payments.Any(payment =>
                        payment.Status == PaymentStatus.Pending)
                ),
                ct);

        if (hasPendingPayment)
        {
            return Conflict(new
            {
                code = "account_has_pending_payment",
                message = "Cannot delete account while payment is pending."
            });
        }

        // Check incoming pending gifts
        var mobile = CouponBook.Business.Auth.AdminActivation
            .NormalizeMobile(user.PhoneNumber!);

        var localMobile = mobile.StartsWith("+9627")
            ? "0" + mobile[4..]
            : mobile;

        var internationalMobile = mobile.TrimStart('+');

        var giftCheckTime = DateTime.UtcNow;

        var hasPendingGift = await _db.Gifts
            .AnyAsync(g =>
                g.Status == GiftStatus.Sent &&
                g.RecipientUserId == null &&
                (
                    g.RecipientMobile == mobile ||
                    g.RecipientMobile == localMobile ||
                    g.RecipientMobile == internationalMobile ||
                    g.RecipientMobile == user.PhoneNumber
                ) &&
                (
                    g.Order.Status == OrderStatus.Pending ||
                    (
                        g.Order.Status == OrderStatus.Paid &&
                        g.Order.PurchasedBook != null &&
                        g.Order.PurchasedBook.OwnerUserId == null &&
                        g.Order.PurchasedBook.Status ==
                            PurchasedBookStatus.Active &&
                        g.Order.PurchasedBook.ExpiresAt > giftCheckTime
                    )
                ),
                ct);

        if (hasPendingGift)
        {
            return Conflict(new
            {
                code = "account_has_pending_gifts",
                message = "You have pending incoming gifts."
            });
        }

        var now = DateTime.UtcNow;

        var otpKey = GetDeleteOtpKey(userId);

        var otp = await _db.OtpCodes
            .Where(x =>
                x.MobileNumber == otpKey &&
                x.UsedAt == null)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(ct);

        if (otp is null ||
            otp.ExpiresAt <= now ||
            otp.Attempts >= 5)
        {
            return BadRequest(new
            {
                code = "invalid_or_expired_otp"
            });
        }

        var verification =
            _otpHasher.VerifyHashedPassword(
                otp,
                otp.CodeHash,
                BuildOtpValue(user, input.Code));

        if (verification ==
            PasswordVerificationResult.Failed)
        {
            otp.Attempts++;

            if (otp.Attempts >= 5)
                otp.UsedAt = now;

            await _db.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);

            return BadRequest(new
            {
                code = "invalid_or_expired_otp"
            });
        }

        var originalPhone = user.PhoneNumber;

        // Clean old OTP activity logs
        await _db.ActivityLogs
            .Where(log =>
                log.Action == "WHATSAPP_OTP" &&
                log.EntityType == "OtpCode" &&
                (
                    log.EntityId == originalPhone ||
                    log.EntityId == mobile ||
                    log.EntityId == localMobile ||
                    log.EntityId == internationalMobile
                ))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        log => log.EntityId,
                        "ANONYMIZED")
                    .SetProperty(
                        log => log.Reason,
                        (string?)null)
                    .SetProperty(
                        log => log.Ip,
                        (string?)null),
                ct);

        // Clean old gift activity logs
        await _db.ActivityLogs
            .Where(log =>
                log.Action == "GIFT_DISPATCH" &&
                log.EntityType == "Gift" &&
                (
                    _db.Gifts.Any(g =>
                        g.Id.ToString() == log.EntityId &&
                        (
                            g.SenderUserId == userId ||
                            g.RecipientUserId == userId
                        ))
                    ||
                    (
                        log.Reason != null &&
                        (
                            log.Reason.StartsWith(
                                "to=" + originalPhone + ";") ||
                            log.Reason.StartsWith(
                                "to=" + mobile + ";") ||
                            log.Reason.StartsWith(
                                "to=" + localMobile + ";") ||
                            log.Reason.StartsWith(
                                "to=" + internationalMobile + ";")
                        )
                    )
                ))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        log => log.Reason,
                        (string?)null)
                    .SetProperty(
                        log => log.Ip,
                        (string?)null),
                ct);

        // Remove registered devices
        await _db.DeviceTokens
            .Where(x => x.UserId == userId)
            .ExecuteDeleteAsync(ct);

        // Remove personal notifications
        await _db.Notifications
            .Where(x => x.UserId == userId)
            .ExecuteDeleteAsync(ct);

        // Remove login and deletion OTP records
        await _db.OtpCodes
            .Where(x =>
                x.MobileNumber == originalPhone ||
                x.MobileNumber == otpKey)
            .ExecuteDeleteAsync(ct);

        // Remove personal WhatsApp message records
        await _db.WhatsAppMessages
            .Where(x =>
                x.UserId == userId ||
                (x.UserId == null &&
                 x.MobileNumber == originalPhone))
            .ExecuteDeleteAsync(ct);

        // Remove Identity claims
        await _db.UserClaims
            .Where(x => x.UserId == userId)
            .ExecuteDeleteAsync(ct);

        // Remove Identity tokens
        await _db.UserTokens
            .Where(x => x.UserId == userId)
            .ExecuteDeleteAsync(ct);

        // Remove external login links
        await _db.UserLogins
            .Where(x => x.UserId == userId)
            .ExecuteDeleteAsync(ct);

        // Remove recipient phone from claimed gifts
        await _db.Gifts
            .Where(x =>
                x.RecipientUserId == userId &&
                x.Status == GiftStatus.Claimed)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.RecipientMobile,
                    ""),
                ct);

        // Remove personal gift messages sent by the user
        await _db.Gifts
            .Where(x => x.SenderUserId == userId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.Message,
                    (string?)null),
                ct);

        // Remove customer reference from payment activity logs
        var customerMetadata =
            System.Text.Json.JsonSerializer.Serialize(
                new
                {
                    customerId = userId
                });

        await _db.ActivityLogs
            .Where(log =>
                log.ActorType == ActorType.System &&
                log.MetadataJson == customerMetadata &&
                (
                    log.Action == "PAYMENT_WEBHOOK" ||
                    log.Action == "PAYMENT_AUTO_REFUND" ||
                    log.Action == "PROMO_PAYMENT_CONFLICT"
                ))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    log => log.MetadataJson,
                    (string?)null),
                ct);

        // Anonymize user profile
        var anonymousName =
            $"deleted_{Guid.NewGuid():N}";

        user.FullName = "Deleted User";

        user.UserName = anonymousName;

        user.NormalizedUserName =
            anonymousName.ToUpperInvariant();

        user.Email = null;

        user.NormalizedEmail = null;

        user.EmailConfirmed = false;

        user.PhoneNumber = null;

        user.PhoneNumberConfirmed = false;

        user.PasswordHash = null;

        user.SecurityStamp =
            Guid.NewGuid().ToString();

        user.ConcurrencyStamp =
            Guid.NewGuid().ToString();

        user.TwoFactorEnabled = false;

        user.IsCustomer = false;

        user.IsAdmin = false;

        user.Status = UserStatus.Blocked;

        user.TotalSavings = 0;

        user.DeletedAt = now;

        // Record account deletion
        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = userId,
            ActorType = ActorType.Customer,
            Action = "DELETE_ACCOUNT",
            EntityType = "User",
            EntityId = userId.ToString(),
            Result = "SUCCESS",
            CreatedAt = now
        });

        await _db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        return Ok(new
        {
            message = "Account deleted successfully",
            deletedAt = now
        });
    }

    // ==========================================
    // HELPER METHODS
    // ==========================================

    private bool TryGetUserId(out int userId)
    {
        userId = 0;

        return User.FindFirst("account_type")?.Value == "User"
            && int.TryParse(
                User.FindFirst("sub")?.Value,
                out userId)
            && userId > 0;
    }

    private async Task<CouponBook.Data.Entities.User?>
        LockUserAsync(
            int userId,
            CancellationToken ct)
    {
        var users = await _db.Users
            .FromSqlInterpolated(
                $"SELECT * FROM \"Users\" WHERE \"Id\" = {userId} FOR UPDATE")
            .ToListAsync(ct);

        return users.SingleOrDefault();
    }

    private static string GetDeleteOtpKey(int userId)
    {
        return $"delete-account:{userId}";
    }

    private static string BuildOtpValue(
        CouponBook.Data.Entities.User user,
        string code)
    {
        return $"delete:{user.Id}:{user.PhoneNumber}:{code}";
    }
}