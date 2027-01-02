using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

public record SendAdminNotificationRequest(
    [Required, StringLength(1000)] string Message,
    [Required] string Audience);

[ApiController]
[Route("api/admin/notifications")]
[Authorize(Policy = "ActiveAdmin")]
public class AdminNotificationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminNotificationsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    public async Task<IActionResult> SendNotification(
        [FromBody] SendAdminNotificationRequest input,
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(
                User.FindFirst("admin_id")?.Value,
                out var adminId) || adminId <= 0)
        {
            return Unauthorized();
        }

        var message = input.Message?.Trim();
        var audience = input.Audience?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(message))
        {
            return BadRequest(new
            {
                code = "notification_message_required"
            });
        }

        if (audience != "all" && audience != "active")
        {
            return BadRequest(new
            {
                code = "invalid_notification_audience"
            });
        }

        var now = DateTime.UtcNow;
        var sendToAll = audience == "all";
        var batchId = Guid.NewGuid().ToString();

        var dataJson = JsonSerializer.Serialize(new
        {
            batchId
        });

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        var createdCount =
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO "Notifications"
                (
                    "UserId",
                    "ProviderUserId",
                    "Type",
                    "Title",
                    "Body",
                    "DataJson",
                    "Channel",
                    "Status",
                    "IsRead",
                    "CreatedAt",
                    "SentAt"
                )
                SELECT
                    u."Id",
                    NULL,
                    'admin_announcement',
                    'Irbidbook',
                    {message},
                    {dataJson},
                    'in_app',
                    'Sent',
                    FALSE,
                    {now},
                    {now}
                FROM "Users" AS u
                WHERE u."IsCustomer" = TRUE
                AND (
                    {sendToAll}
                    OR u."Status" = 'Active'
                )
                """,
                cancellationToken);

        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = adminId,
            ActorType = ActorType.Admin,
            AdminId = adminId,
            Action = "SEND_NOTIFICATION",
            EntityType = "NotificationBatch",
            EntityId = batchId,

            Result = createdCount > 0
                ? "SUCCESS"
                : "NO_RECIPIENTS",

            MetadataJson = JsonSerializer.Serialize(new
            {
                audience,
                recipientsCount = createdCount
            }),

            Ip = HttpContext.Connection
                .RemoteIpAddress?.ToString(),

            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            message = createdCount > 0
                ? "Notification sent successfully"
                : "No matching customers found",

            batchId,
            audience,
            recipientsCount = createdCount,
            createdAt = now
        });
    }
}   