using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using CouponBook.Business.Auth;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CouponBook.Api.Controllers;

public sealed record UpdateAdminProfileRequest(
    [Required, MaxLength(150)]
    string Name,

    [Required, EmailAddress, MaxLength(150)]
    string Email,

    [MaxLength(128)]
    string? CurrentPassword = null);

public sealed record ChangeAdminPasswordRequest(
    [Required, MaxLength(128)]
    string CurrentPassword,

    [Required, MinLength(8), MaxLength(128)]
    string NewPassword,

    [Required, MaxLength(128)]
    string ConfirmPassword);

[ApiController]
[Route("api/admin/profile")]
[Authorize(Policy = "ActiveAdmin")]
public class AdminProfileController : ControllerBase
{
    private readonly AppDbContext _db;

    private readonly PasswordHasher<Admin> _passwordHasher
        = new PasswordHasher<Admin>();

    public AdminProfileController(AppDbContext db)
    {
        _db = db;
    }

    // ==========================================
    // 1. GET ADMIN PROFILE
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> GetProfile(
        CancellationToken cancellationToken)
    {
        if (!TryGetAdminId(out var adminId))
        {
            return Forbid();
        }

        var admin = await _db.Admins
            .AsNoTracking()
            .Where(a =>
                a.Id == adminId &&
                a.IsActive &&
                a.IsActivated)
            .Select(a => new
            {
                id = a.Id,
                name = a.Name,
                email = a.Email,
                phone = a.PhoneNumber,
                role = "مدير المنصة",
                phoneNumberConfirmed = a.PhoneNumberConfirmed,
                twoFactorEnabled = a.TwoFactorEnabled,
                isActive = a.IsActive,
                isActivated = a.IsActivated,
                activatedAt = a.ActivatedAt,
                createdAt = a.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (admin is null)
        {
            return Forbid();
        }

        return Ok(admin);
    }

    // ==========================================
    // 2. UPDATE ADMIN PROFILE
    // ==========================================

    [HttpPut]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> UpdateProfile(
        UpdateAdminProfileRequest input,
        CancellationToken cancellationToken)
    {
        if (!TryGetAdminId(out var adminId))
        {
            return Forbid();
        }

        var name = input.Name.Trim();

        var email = input.Email
            .Trim()
            .ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(name) ||
            !name.Any(char.IsLetter))
        {
            return BadRequest(new
            {
                code = "invalid_admin_name"
            });
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            var admin = await LockAdminAsync(
                adminId,
                cancellationToken);

            if (admin is null ||
                !admin.IsActive ||
                !admin.IsActivated)
            {
                return Forbid();
            }

            var emailChanged = !string.Equals(
                admin.Email,
                email,
                StringComparison.OrdinalIgnoreCase);

            var nameChanged = admin.Name != name;

            if (emailChanged)
            {
                if (string.IsNullOrWhiteSpace(
                        input.CurrentPassword))
                {
                    return BadRequest(new
                    {
                        code = "current_password_required"
                    });
                }

                if (!VerifyPassword(
                        admin,
                        input.CurrentPassword))
                {
                    return BadRequest(new
                    {
                        code = "incorrect_current_password"
                    });
                }

                await _db.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT pg_advisory_xact_lock(hashtext({email})::bigint)",
                    cancellationToken);

                var emailExists =
                    await AdminActivation.EmailExistsAsync(
                        _db,
                        email,
                        admin.Id,
                        cancellationToken);

                if (emailExists)
                {
                    return Conflict(new
                    {
                        code = "email_unavailable"
                    });
                }
            }

            admin.Name = name;
            admin.Email = email;

            AddActivityLog(
                admin.Id,
                "UPDATE_ADMIN_PROFILE",
                new
                {
                    nameChanged,
                    emailChanged
                });

            await _db.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return Ok(new
            {
                message = "Profile updated successfully",

                admin = new
                {
                    id = admin.Id,
                    name = admin.Name,
                    email = admin.Email,
                    phone = admin.PhoneNumber,
                    role = "مدير المنصة"
                }
            });
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pg
                && pg.SqlState ==
                   PostgresErrorCodes.UniqueViolation
                && pg.ConstraintName == "IX_Admins_Email")
        {
            return Conflict(new
            {
                code = "email_unavailable"
            });
        }
    }

    // ==========================================
    // 3. CHANGE ADMIN PASSWORD
    // ==========================================

    [HttpPut("change-password")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ChangePassword(
        ChangeAdminPasswordRequest input,
        CancellationToken cancellationToken)
    {
        if (!TryGetAdminId(out var adminId))
        {
            return Forbid();
        }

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

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        var admin = await LockAdminAsync(
            adminId,
            cancellationToken);

        if (admin is null ||
            !admin.IsActive ||
            !admin.IsActivated)
        {
            return Forbid();
        }

        if (!VerifyPassword(
                admin,
                input.CurrentPassword))
        {
            return BadRequest(new
            {
                code = "incorrect_current_password"
            });
        }

        if (VerifyPassword(
                admin,
                input.NewPassword))
        {
            return BadRequest(new
            {
                code = "new_password_must_be_different"
            });
        }

        admin.PasswordHash =
            _passwordHasher.HashPassword(
                admin,
                input.NewPassword);

        admin.SessionVersion++;

        AddActivityLog(
            admin.Id,
            "CHANGE_ADMIN_PASSWORD",
            null);

        await _db.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        return Ok(new
        {
            message = "Password changed successfully"
        });
    }

    // ==========================================
    // HELPER METHODS
    // ==========================================

    private bool TryGetAdminId(out int adminId)
    {
        return int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out adminId) && adminId > 0;
    }

    private async Task<Admin?> LockAdminAsync(
        int adminId,
        CancellationToken cancellationToken)
    {
        var admins = await _db.Admins
            .FromSqlInterpolated(
                $"SELECT * FROM \"Admins\" WHERE \"Id\" = {adminId} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return admins.SingleOrDefault();
    }

    private bool VerifyPassword(
        Admin admin,
        string password)
    {
        if (string.IsNullOrWhiteSpace(admin.PasswordHash))
        {
            return false;
        }

        var result =
            _passwordHasher.VerifyHashedPassword(
                admin,
                admin.PasswordHash,
                password);

        return result != PasswordVerificationResult.Failed;
    }

    private void AddActivityLog(
        int adminId,
        string action,
        object? metadata)
    {
        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = adminId,
            ActorType = ActorType.Admin,
            AdminId = adminId,
            Action = action,
            EntityType = "Admin",
            EntityId = adminId.ToString(),
            Result = "SUCCESS",

            MetadataJson = metadata is null
                ? null
                : JsonSerializer.Serialize(metadata),

            Ip = HttpContext.Connection
                .RemoteIpAddress?.ToString(),

            CreatedAt = DateTime.UtcNow
        });
    }
}