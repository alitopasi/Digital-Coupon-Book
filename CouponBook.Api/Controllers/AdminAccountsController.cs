using System.ComponentModel.DataAnnotations;
using CouponBook.Business.Auth;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CouponBook.Api.Controllers;

public sealed record CreateAdminRequest(
    [Required, MaxLength(150)]
    string FullName,

    [Required, MaxLength(30)]
    string Mobile);

[ApiController]
[Route("api/admin/admins")]
[Authorize(Policy = "ActiveAdmin")]
public class AdminAccountsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminAccountsController(AppDbContext db)
    {
        _db = db;
    }

    // ==========================================
    // Add New Admin
    // ==========================================

    [HttpPost]
    public async Task<IActionResult> CreateAdmin(
        CreateAdminRequest request,
        CancellationToken cancellationToken)
    {
        // Get current admin ID
        if (!int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out var currentAdminId))
        {
            return Forbid();
        }

        // Validate full name
        var fullName = request.FullName.Trim();

        if (string.IsNullOrWhiteSpace(fullName))
        {
            return BadRequest(new
            {
                code = "invalid_admin_name"
            });
        }

        // Normalize mobile number
        var mobile = AdminActivation.NormalizeMobile(
            request.Mobile);

        // Validate mobile number
        if (!AdminActivation.IsValidMobile(mobile))
        {
            return BadRequest(new
            {
                code = "invalid_mobile_number"
            });
        }

        // Check duplicate mobile number
        var mobileExists = await _db.Admins
            .AnyAsync(
                a => a.PhoneNumber == mobile,
                cancellationToken);

        if (mobileExists)
        {
            return Conflict(new
            {
                code = "admin_mobile_already_exists"
            });
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            // Create new admin
            var admin = new Admin
            {
                Name = fullName,

                PhoneNumber = mobile,

                Email = null,

                PasswordHash = null,

                PhoneNumberConfirmed = false,

                IsActivated = false,

                IsActive = true,

                TwoFactorEnabled = true,

                ActivatedAt = null,

                CreatedAt = DateTime.UtcNow
            };

            _db.Admins.Add(admin);

            await _db.SaveChangesAsync(
                cancellationToken);

            // Record admin activity
            var activityLog = new ActivityLog
            {
                ActorId = currentAdminId,

                ActorType = ActorType.Admin,

                AdminId = currentAdminId,

                Action = "CREATE_ADMIN",

                EntityType = "Admin",

                EntityId = admin.Id.ToString(),

                Result = "SUCCESS",

                Ip = HttpContext.Connection
                    .RemoteIpAddress?.ToString(),

                CreatedAt = DateTime.UtcNow
            };

            _db.ActivityLogs.Add(activityLog);

            await _db.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            // Return created admin information
            return StatusCode(
                StatusCodes.Status201Created,
                new
                {
                    message = "Admin created successfully",

                    admin = new
                    {
                        id = admin.Id,
                        fullName = admin.Name,
                        mobile = admin.PhoneNumber,
                        isActivated = admin.IsActivated,
                        isActive = admin.IsActive,
                        createdAt = admin.CreatedAt
                    }
                });
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pg
                && pg.SqlState ==
                   PostgresErrorCodes.UniqueViolation
                && pg.ConstraintName ==
                   "IX_Admins_PhoneNumber")
        {
            return Conflict(new
            {
                code = "admin_mobile_already_exists"
            });
        }
    }
}