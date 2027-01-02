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

public sealed record FirstLoginPhone(
    [Required, MaxLength(30)] string Mobile);

public sealed record FirstLoginCode(
    [Required, MaxLength(30)] string Mobile,

    [Required, RegularExpression("^[0-9]{6}$")]
    string Code);

public sealed record SetupCredentials(
    [Required, MaxLength(30)]
    string Mobile,

    [Required, RegularExpression("^[A-F0-9]{64}$")]
    string SetupToken,

    [Required, EmailAddress, MaxLength(150)]
    string Email,

    [Required, MinLength(8), MaxLength(128)]
    string Password,

    [Required, MaxLength(128)]
    string ConfirmPassword);

[ApiController]
[AllowAnonymous]
[EnableRateLimiting("auth")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
[Route("api/auth/admin/first-login")]
public class AdminFirstLoginController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITokenService _tokens;
    private readonly IDataProtectionProvider _protection;
    private readonly IWebHostEnvironment _environment;

    private readonly PasswordHasher<Admin> _passwordHasher
        = new PasswordHasher<Admin>();

    public AdminFirstLoginController(
        AppDbContext db,
        ITokenService tokens,
        IDataProtectionProvider protection,
        IWebHostEnvironment environment)
    {
        _db = db;
        _tokens = tokens;
        _protection = protection;
        _environment = environment;
    }

    // Local development only
    private bool LocalDebug =>
        _environment.IsDevelopment() &&
        System.Diagnostics.Debugger.IsAttached &&
        HttpContext.Connection.RemoteIpAddress is { } ip &&
        System.Net.IPAddress.IsLoopback(
            ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip);

    // Find and lock the admin account
    private async Task<Admin?> FindPendingAdminAsync(
        string mobile,
        CancellationToken ct)
    {
        var phone = AdminActivation.NormalizeMobile(mobile);

        if (!AdminActivation.IsValidMobile(phone))
            return null;

        var admins = await _db.Admins
            .FromSqlInterpolated(
                $"SELECT * FROM \"Admins\" WHERE \"PhoneNumber\" = {phone} FOR UPDATE")
            .ToListAsync(ct);

        var admin = admins.SingleOrDefault();

        if (admin == null ||
            !AdminActivation.CanActivate(admin))
        {
            return null;
        }

        return admin;
    }

    // Protect OTP code
    private IDataProtector GetProtector(
        int adminId,
        string mobile)
    {
        return _protection.CreateProtector(
            "CouponBook.Admin.FirstLogin.Local",
            adminId.ToString(),
            mobile);
    }

    // Hash setup token
    private static string HashToken(string token)
    {
        return Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(token)));
    }

    // ==========================================
    // 1. REQUEST ADMIN OTP
    // ==========================================

    [HttpPost("request")]
    public async Task<IActionResult> RequestCode(
        FirstLoginPhone input,
        CancellationToken ct)
    {
        if (!LocalDebug)
            return NotFound();

        var mobile =
            AdminActivation.NormalizeMobile(input.Mobile);

        var accepted = Accepted(new
        {
            status = "accepted"
        });

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        var admin = await FindPendingAdminAsync(
            mobile,
            ct);

        if (admin == null)
            return accepted;

        var activation = await _db.AdminActivationTokens
            .SingleOrDefaultAsync(
                x => x.AdminId == admin.Id,
                ct);

        var now = DateTime.UtcNow;

        if (activation == null)
        {
            activation = new AdminActivationToken
            {
                AdminId = admin.Id,
                MobileNumber = mobile,
                CreatedAt = now,
                RequestWindowStart = now
            };

            _db.AdminActivationTokens.Add(activation);
        }

        // Reset limits after 10 minutes
        if (activation.RequestWindowStart == null ||
            activation.RequestWindowStart.Value
                .AddMinutes(10) <= now)
        {
            activation.RequestWindowStart = now;
            activation.RequestCount = 0;
            activation.OtpAttempts = 0;
        }

        // Maximum 5 requests and attempts
        if (activation.RequestCount >= 5 ||
            activation.OtpAttempts >= 5)
        {
            return accepted;
        }

        // Wait 60 seconds before requesting another OTP
        if (activation.LastRequestedAt.HasValue &&
            activation.LastRequestedAt.Value
                .AddSeconds(60) > now)
        {
            return accepted;
        }

        // Generate 6-digit OTP
        var code = RandomNumberGenerator
            .GetInt32(100000, 1000000)
            .ToString();

        activation.MobileNumber = mobile;

        activation.ProtectedOtpCode =
            GetProtector(admin.Id, mobile)
                .Protect(code);

        activation.OtpExpiresAt = now.AddMinutes(5);

        activation.IsOtpVerified = false;

        activation.RequestCount++;

        activation.LastRequestedAt = now;

        // Invalidate previous setup token
        activation.SetupTokenHash = null;
        activation.SetupTokenExpiresAt = null;

        await _db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        // Temporary OTP inspection in Visual Studio
        if (System.Diagnostics.Debugger.IsAttached)
        {
            System.Diagnostics.Debugger.Break();
        }

        GC.KeepAlive(code);

        return accepted;
    }

    // ==========================================
    // 2. VERIFY ADMIN OTP
    // ==========================================

    [HttpPost("verify")]
    public async Task<IActionResult> VerifyCode(
        FirstLoginCode input,
        CancellationToken ct)
    {
        if (!LocalDebug)
            return NotFound();

        var rejected = Unauthorized(new
        {
            code = "invalid_or_expired_otp"
        });

        var mobile =
            AdminActivation.NormalizeMobile(input.Mobile);

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        var admin = await FindPendingAdminAsync(
            mobile,
            ct);

        if (admin == null)
            return rejected;

        var activation = await _db.AdminActivationTokens
            .SingleOrDefaultAsync(
                x => x.AdminId == admin.Id,
                ct);

        if (activation == null ||
            activation.MobileNumber != mobile ||
            activation.IsOtpVerified ||
            activation.OtpAttempts >= 5 ||
            activation.OtpExpiresAt == null ||
            activation.OtpExpiresAt.Value <= DateTime.UtcNow ||
            string.IsNullOrWhiteSpace(
                activation.ProtectedOtpCode))
        {
            return rejected;
        }

        string originalCode;

        try
        {
            originalCode = GetProtector(admin.Id, mobile)
                .Unprotect(activation.ProtectedOtpCode);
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
            activation.OtpAttempts++;

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return rejected;
        }

        // Consume OTP
        activation.IsOtpVerified = true;

        activation.ProtectedOtpCode = null;
        activation.OtpExpiresAt = null;

        // Generate temporary setup token
        var setupToken = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));

        activation.SetupTokenHash =
            HashToken(setupToken);

        activation.SetupTokenExpiresAt =
            DateTime.UtcNow.AddMinutes(10);

        await _db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        return Ok(new
        {
            setupToken = setupToken,
            expiresIn = 600
        });
    }

    // ==========================================
    // 3. SET ADMIN EMAIL AND PASSWORD
    // ==========================================

    [HttpPost("complete")]
    public async Task<IActionResult> Complete(
        SetupCredentials input,
        CancellationToken ct)
    {
        if (!LocalDebug)
            return NotFound();

        if (input.Password != input.ConfirmPassword)
        {
            return BadRequest(new
            {
                code = "password_mismatch"
            });
        }

        // Match the current password requirements
        if (input.Password.Length < 8 ||
            !input.Password.Any(char.IsDigit) ||
            !input.Password.Any(char.IsLower))
        {
            return BadRequest(new
            {
                code = "weak_password"
            });
        }

        var rejected = Unauthorized(new
        {
            code = "invalid_or_expired_setup"
        });

        var mobile =
            AdminActivation.NormalizeMobile(input.Mobile);

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        var admin = await FindPendingAdminAsync(
            mobile,
            ct);

        if (admin == null)
            return rejected;

        var activation = await _db.AdminActivationTokens
            .SingleOrDefaultAsync(
                x => x.AdminId == admin.Id,
                ct);

        if (activation == null ||
            activation.MobileNumber != mobile ||
            !activation.IsOtpVerified ||
            activation.SetupTokenExpiresAt == null ||
            activation.SetupTokenExpiresAt.Value
                <= DateTime.UtcNow ||
            string.IsNullOrWhiteSpace(
                activation.SetupTokenHash))
        {
            return rejected;
        }

        // Validate setup token
        var incomingHash = HashToken(input.SetupToken);

        var validToken =
            CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(
                    activation.SetupTokenHash),
                Encoding.UTF8.GetBytes(incomingHash));

        if (!validToken)
            return rejected;

        // Normalize email
        var email = input.Email
            .Trim()
            .ToLowerInvariant();

        // Prevent simultaneous registration
        // with the same email
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext({email})::bigint)",
            ct);

        // Check email availability
        var emailExists =
            await AdminActivation.EmailExistsAsync(
                _db,
                email,
                admin.Id,
                ct);

        if (emailExists)
        {
            return Conflict(new
            {
                code = "email_unavailable"
            });
        }

        // Save admin credentials
        admin.Email = email;

        admin.PasswordHash =
            _passwordHasher.HashPassword(
                admin,
                input.Password);

        admin.IsActivated = true;

        admin.ActivatedAt = DateTime.UtcNow;

        // Real phone confirmation will be enabled
        // after integrating WhatsApp delivery.
        admin.PhoneNumberConfirmed = false;

        // Remove temporary activation record
        _db.AdminActivationTokens.Remove(activation);

        await _db.SaveChangesAsync(ct);

        // Generate Admin JWT
        var token = _tokens.CreateAdminAccessToken(admin);

        await transaction.CommitAsync(ct);

        return Ok(new
        {
            accessToken = token.Value,

            tokenType = "Bearer",

            expiresIn = token.ExpiresInSeconds,

            user = new
            {
                id = admin.Id,
                fullName = admin.Name,
                mobile = admin.PhoneNumber,
                email = admin.Email,
                isAdmin = true,
                isCustomer = false,
                isProvider = false,
                isActivated = admin.IsActivated
            }
        });
    }
}