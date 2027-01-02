using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using CouponBook.Business.Auth;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

public sealed record AdminForgotPasswordRequest(
    [Required, EmailAddress, MaxLength(150)]
    string Email);

public sealed record AdminVerifyResetCodeRequest(
    [Required, EmailAddress, MaxLength(150)]
    string Email,

    [Required, RegularExpression("^[0-9]{6}$")]
    string Code);

public sealed record AdminResetPasswordRequest(
    [Required, EmailAddress, MaxLength(150)]
    string Email,

    [Required, RegularExpression("^[A-F0-9]{64}$")]
    string ResetToken,

    [Required, MinLength(8), MaxLength(128)]
    string NewPassword,

    [Required, MaxLength(128)]
    string ConfirmPassword);

[ApiController]
[AllowAnonymous]
[EnableRateLimiting("auth")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
[Route("api/auth/admin/forgot-password")]
public class AdminForgotPasswordController : ControllerBase
{
    private readonly AppDbContext _db;

    private readonly IDataProtectionProvider _protection;

    private readonly IWebHostEnvironment _environment;

    private readonly PasswordHasher<Admin> _passwordHasher
        = new PasswordHasher<Admin>();

    public AdminForgotPasswordController(
        AppDbContext db,
        IDataProtectionProvider protection,
        IWebHostEnvironment environment)
    {
        _db = db;
        _protection = protection;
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
    // 1. REQUEST PASSWORD RESET OTP
    // ==========================================

    [HttpPost("request")]
    public async Task<IActionResult> RequestCode(
        AdminForgotPasswordRequest input,
        CancellationToken ct)
    {
        if (!LocalDebug)
            return NotFound();

        var accepted = Accepted(new
        {
            status = "accepted"
        });

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        var admin = await FindAdminAsync(
            input.Email,
            ct);

        if (admin is null)
            return accepted;

        var mobile = admin.PhoneNumber!;

        var reset = await _db.AdminPasswordResetTokens
            .SingleOrDefaultAsync(
                x => x.AdminId == admin.Id,
                ct);

        var now = DateTime.UtcNow;

        if (reset is null)
        {
            reset = new AdminPasswordResetToken
            {
                AdminId = admin.Id,
                MobileNumber = mobile,
                CreatedAt = now,
                RequestWindowStart = now
            };

            _db.AdminPasswordResetTokens.Add(reset);
        }

        // Reset request limits after 10 minutes
        if (reset.RequestWindowStart is null ||
            reset.RequestWindowStart.Value
                .AddMinutes(10) <= now)
        {
            reset.RequestWindowStart = now;
            reset.RequestCount = 0;
            reset.OtpAttempts = 0;
        }

        // Maximum requests and verification attempts
        if (reset.RequestCount >= 5 ||
            reset.OtpAttempts >= 5)
        {
            return accepted;
        }

        // Wait 60 seconds before requesting another code
        if (reset.LastRequestedAt.HasValue &&
            reset.LastRequestedAt.Value
                .AddSeconds(60) > now)
        {
            return accepted;
        }

        // Generate six-digit OTP
        var code = RandomNumberGenerator
            .GetInt32(100000, 1000000)
            .ToString();

        reset.MobileNumber = mobile;

        reset.ProtectedOtpCode =
            GetProtector(admin)
                .Protect(code);

        reset.OtpExpiresAt = now.AddMinutes(5);

        reset.IsOtpVerified = false;

        reset.RequestCount++;

        reset.LastRequestedAt = now;

        // Invalidate previous reset token
        reset.ResetTokenHash = null;
        reset.ResetTokenExpiresAt = null;
        reset.UsedAt = null;

        await _db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        // Inspect OTP locally using Visual Studio
        if (LocalDebug)
        {
            System.Diagnostics.Debugger.Break();
        }

        GC.KeepAlive(code);

        return accepted;
    }

    // ==========================================
    // 2. VERIFY PASSWORD RESET OTP
    // ==========================================

    [HttpPost("verify")]
    public async Task<IActionResult> VerifyCode(
        AdminVerifyResetCodeRequest input,
        CancellationToken ct)
    {
        if (!LocalDebug)
            return NotFound();

        var rejected = Unauthorized(new
        {
            code = "invalid_or_expired_otp"
        });

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        var admin = await FindAdminAsync(
            input.Email,
            ct);

        if (admin is null)
            return rejected;

        var reset = await _db.AdminPasswordResetTokens
            .SingleOrDefaultAsync(
                x => x.AdminId == admin.Id,
                ct);

        var now = DateTime.UtcNow;

        if (reset is null ||
            reset.MobileNumber != admin.PhoneNumber ||
            reset.IsOtpVerified ||
            reset.UsedAt.HasValue ||
            reset.OtpAttempts >= 5 ||
            reset.OtpExpiresAt is null ||
            reset.OtpExpiresAt.Value <= now ||
            string.IsNullOrWhiteSpace(
                reset.ProtectedOtpCode))
        {
            return rejected;
        }

        string originalCode;

        try
        {
            originalCode = GetProtector(admin)
                .Unprotect(reset.ProtectedOtpCode);
        }
        catch (CryptographicException)
        {
            return rejected;
        }

        var validCode =
            CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(originalCode),
                Encoding.UTF8.GetBytes(input.Code));

        if (!validCode)
        {
            reset.OtpAttempts++;

            if (reset.OtpAttempts >= 5)
            {
                reset.ProtectedOtpCode = null;
                reset.OtpExpiresAt = null;
            }

            await _db.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);

            return rejected;
        }

        // Consume OTP
        reset.IsOtpVerified = true;

        reset.ProtectedOtpCode = null;
        reset.OtpExpiresAt = null;

        // Generate temporary reset token
        var resetToken = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));

        reset.ResetTokenHash =
            HashResetToken(resetToken, admin);

        reset.ResetTokenExpiresAt =
            now.AddMinutes(10);

        await _db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        return Ok(new
        {
            resetToken,
            expiresIn = 600
        });
    }

    // ==========================================
    // 3. RESET ADMIN PASSWORD
    // ==========================================

    [HttpPost("reset")]
    public async Task<IActionResult> ResetPassword(
        AdminResetPasswordRequest input,
        CancellationToken ct)
    {
        if (!LocalDebug)
            return NotFound();

        if (input.NewPassword != input.ConfirmPassword)
        {
            return BadRequest(new
            {
                code = "passwords_do_not_match"
            });
        }

        if (input.NewPassword.Length < 8 ||
            !input.NewPassword.Any(char.IsDigit) ||
            !input.NewPassword.Any(char.IsLower))
        {
            return BadRequest(new
            {
                code = "weak_password"
            });
        }

        var rejected = Unauthorized(new
        {
            code = "invalid_or_expired_reset_token"
        });

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        var admin = await FindAdminAsync(
            input.Email,
            ct);

        if (admin is null)
            return rejected;

        var reset = await _db.AdminPasswordResetTokens
            .SingleOrDefaultAsync(
                x => x.AdminId == admin.Id,
                ct);

        var now = DateTime.UtcNow;

        if (reset is null ||
            reset.MobileNumber != admin.PhoneNumber ||
            !reset.IsOtpVerified ||
            reset.UsedAt.HasValue ||
            reset.ResetTokenExpiresAt is null ||
            reset.ResetTokenExpiresAt.Value <= now ||
            string.IsNullOrWhiteSpace(
                reset.ResetTokenHash))
        {
            return rejected;
        }

        var submittedHash =
            HashResetToken(input.ResetToken, admin);

        var validToken =
            CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(
                    reset.ResetTokenHash),
                Encoding.UTF8.GetBytes(
                    submittedHash));

        if (!validToken)
            return rejected;

        // Prevent reusing current password
        var passwordResult =
            _passwordHasher.VerifyHashedPassword(
                admin,
                admin.PasswordHash!,
                input.NewPassword);

        if (passwordResult !=
            PasswordVerificationResult.Failed)
        {
            return BadRequest(new
            {
                code = "new_password_must_be_different"
            });
        }

        // Save new password
        admin.PasswordHash =
            _passwordHasher.HashPassword(
                admin,
                input.NewPassword);

        admin.SessionVersion++;

        // Invalidate all reset credentials
        reset.UsedAt = now;
        reset.ResetTokenHash = null;
        reset.ResetTokenExpiresAt = null;
        reset.ProtectedOtpCode = null;
        reset.OtpExpiresAt = null;
        reset.IsOtpVerified = false;

        // Record activity
        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = admin.Id,
            ActorType = ActorType.Admin,
            AdminId = admin.Id,
            Action = "RESET_ADMIN_PASSWORD",
            EntityType = "Admin",
            EntityId = admin.Id.ToString(),
            Result = "SUCCESS",

            Ip = HttpContext.Connection
                .RemoteIpAddress?.ToString(),

            CreatedAt = now
        });

        await _db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        return Ok(new
        {
            message = "Password reset successfully"
        });
    }

    // ==========================================
    // HELPER METHODS
    // ==========================================

    private async Task<Admin?> FindAdminAsync(
        string email,
        CancellationToken ct)
    {
        var normalizedEmail = email
            .Trim()
            .ToLowerInvariant();

        var admins = await _db.Admins
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM "Admins"
                WHERE LOWER("Email") = {normalizedEmail}
                FOR UPDATE
                """)
            .ToListAsync(ct);

        if (admins.Count != 1)
            return null;

        var admin = admins[0];

        if (!admin.IsActive ||
            !AdminActivation.IsComplete(admin) ||
            string.IsNullOrWhiteSpace(admin.PhoneNumber) ||
            !AdminActivation.IsValidMobile(
                admin.PhoneNumber))
        {
            return null;
        }

        // Unconfirmed numbers are allowed only
        // during local debugging.
        if (!admin.PhoneNumberConfirmed && !LocalDebug)
            return null;

        return admin;
    }

    private IDataProtector GetProtector(Admin admin)
    {
        return _protection.CreateProtector(
            "CouponBook.Admin.PasswordReset.Local",
            admin.Id.ToString(),
            admin.PhoneNumber!,
            admin.Email!,
            admin.PasswordHash!);
    }

    private static string HashResetToken(
        string token,
        Admin admin)
    {
        var value = JsonSerializerForToken(
            token,
            admin);

        return Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(value)));
    }

    private static string JsonSerializerForToken(
        string token,
        Admin admin)
    {
        return System.Text.Json.JsonSerializer.Serialize(
            new
            {
                token,
                admin.Id,
                admin.Email,
                admin.PhoneNumber,
                admin.PasswordHash
            });
    }
}