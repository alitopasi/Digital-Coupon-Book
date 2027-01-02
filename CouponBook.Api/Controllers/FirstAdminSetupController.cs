using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using CouponBook.Business.Auth;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

public sealed record FirstAdminSetupRequest(
    [Required, MaxLength(200)] string SetupKey,
    [Required, MaxLength(100)] string FullName,
    [Required, MaxLength(30)] string Mobile,
    [Required, EmailAddress, MaxLength(150)] string Email,
    [Required, MinLength(8), MaxLength(128)] string Password);

[ApiController]
[AllowAnonymous]
[EnableRateLimiting("auth")]
[Route("api/auth/admin/setup")]
public class FirstAdminSetupController(
    AppDbContext db,
    ITokenService tokens,
    IConfiguration config) : ControllerBase
{
    // Works only until the first admin is activated
    [HttpPost]
    public async Task<IActionResult> Setup(FirstAdminSetupRequest input, CancellationToken ct)
    {
        var key = config["FirstAdmin:SetupKey"];

        if (string.IsNullOrWhiteSpace(key) || key.Length < 16 ||
            !CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(key)),
                SHA256.HashData(Encoding.UTF8.GetBytes(input.SetupKey))))
        {
            return Unauthorized(new { code = "invalid_setup_key" });
        }

        if (!input.Password.Any(char.IsDigit) || !input.Password.Any(char.IsLower))
            return BadRequest(new { code = "weak_password" });

        var mobile = AdminActivation.NormalizeMobile(input.Mobile);
        if (!AdminActivation.IsValidMobile(mobile))
            return BadRequest(new { code = "invalid_mobile" });

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(73492001)", ct);

        if (await db.Admins.AnyAsync(a => a.IsActivated, ct))
            return Conflict(new { code = "setup_closed" });

        // Reuse the pending admin created by the seeder, if there is one
        var admin = await db.Admins.OrderBy(a => a.Id).FirstOrDefaultAsync(ct);
        var isNew = admin == null;
        admin ??= new Admin { CreatedAt = DateTime.UtcNow, TwoFactorEnabled = true };

        var email = input.Email.Trim().ToLowerInvariant();
        if (await AdminActivation.EmailExistsAsync(db, email, admin.Id, ct))
            return Conflict(new { code = "email_unavailable" });

        admin.Name = input.FullName.Trim();
        admin.PhoneNumber = mobile;
        admin.Email = email;
        admin.PasswordHash = new PasswordHasher<Admin>().HashPassword(admin, input.Password);
        admin.IsActive = true;
        admin.IsActivated = true;
        admin.ActivatedAt = DateTime.UtcNow;
        admin.PhoneNumberConfirmed = false;

        if (isNew) db.Admins.Add(admin);
        await db.SaveChangesAsync(ct);

        var token = tokens.CreateAdminAccessToken(admin);
        await transaction.CommitAsync(ct);

        return Ok(new
        {
            accessToken = token.Value,
            expiresIn = token.ExpiresInSeconds,
            user = new { id = admin.Id, email = admin.Email, mobile = admin.PhoneNumber }
        });
    }
}
