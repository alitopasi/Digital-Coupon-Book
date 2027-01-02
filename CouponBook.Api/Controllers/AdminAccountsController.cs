using System.ComponentModel.DataAnnotations;
using CouponBook.Business.Auth;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CouponBook.Api.Controllers;

public sealed record CreateAdminRequest(
    [Required, MaxLength(150)]
    string FullName,

    [Required, MaxLength(30)]
    string Mobile,

    [Required, EmailAddress, MaxLength(150)]
    string Email,

    [Required, MinLength(8), MaxLength(128)]
    string Password);

public sealed record AdminStatusRequest(
    [Required] string Status);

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
    // List Admins
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> ListAdmins(CancellationToken ct)
    {
        var admins = await _db.Admins
            .OrderBy(a => a.Id)
            .Select(a => new
            {
                id = a.Id,
                fullName = a.Name,
                email = a.Email,
                mobile = a.PhoneNumber,
                isActive = a.IsActive,
                createdAt = a.CreatedAt
            })
            .ToListAsync(ct);

        var firstId = admins.Count > 0 ? admins[0].id : 0;

        return Ok(admins.Select(a => new
        {
            a.id,
            a.fullName,
            a.email,
            a.mobile,
            a.isActive,
            a.createdAt,
            isPrimary = a.id == firstId
        }));
    }

    // ==========================================
    // Suspend / Activate
    // ==========================================

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> SetStatus(
        int id, AdminStatusRequest request, CancellationToken ct)
    {
        if (request.Status is not ("active" or "suspended"))
            return BadRequest(new { message = "حالة غير صحيحة." });

        var (admin, currentId, error) = await FindEditableAsync(id, ct);
        if (error != null) return error;

        admin!.IsActive = request.Status == "active";
        Log(currentId, "UPDATE_ADMIN_STATUS", id);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    // ==========================================
    // Delete
    // ==========================================

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteAdmin(int id, CancellationToken ct)
    {
        var (admin, currentId, error) = await FindEditableAsync(id, ct);
        if (error != null) return error;

        _db.Admins.Remove(admin!);
        Log(currentId, "DELETE_ADMIN", id);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "لا يمكن حذف أدمن له سجلات. استخدم الإيقاف." });
        }

        return NoContent();
    }

    // The first admin and your own account cannot be changed
    private async Task<(Admin? Admin, int CurrentId, IActionResult? Error)> FindEditableAsync(
        int id, CancellationToken ct)
    {
        if (!int.TryParse(User.FindFirst("admin_id")?.Value, out var currentId))
            return (null, 0, Forbid());

        var admin = await _db.Admins.SingleOrDefaultAsync(a => a.Id == id, ct);
        if (admin == null)
            return (null, currentId, NotFound(new { message = "الحساب غير موجود." }));

        var firstId = await _db.Admins.MinAsync(a => a.Id, ct);
        if (id == currentId || id == firstId)
            return (null, currentId, BadRequest(new { message = "لا يمكن تعديل هذا الحساب." }));

        return (admin, currentId, null);
    }

    private void Log(int actorId, string action, int targetId)
    {
        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = actorId,
            ActorType = ActorType.Admin,
            AdminId = actorId,
            Action = action,
            EntityType = "Admin",
            EntityId = targetId.ToString(),
            Result = "SUCCESS",
            Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
            CreatedAt = DateTime.UtcNow
        });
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

        if (!request.Password.Any(char.IsDigit) ||
            !request.Password.Any(char.IsLower))
        {
            return BadRequest(new { message = "كلمة المرور ضعيفة." });
        }

        var email = request.Email.Trim().ToLowerInvariant();

        if (await AdminActivation.EmailExistsAsync(
            _db, email, 0, cancellationToken))
        {
            return Conflict(new { message = "البريد الإلكتروني مستخدم." });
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
                message = "رقم الهاتف مستخدم."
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

                Email = email,

                PasswordHash = null,

                PhoneNumberConfirmed = false,

                IsActivated = true,

                IsActive = true,

                TwoFactorEnabled = true,

                ActivatedAt = DateTime.UtcNow,

                CreatedAt = DateTime.UtcNow
            };

            admin.PasswordHash = new PasswordHasher<Admin>()
                .HashPassword(admin, request.Password);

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