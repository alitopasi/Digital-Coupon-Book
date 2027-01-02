using System.ComponentModel.DataAnnotations;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize(Roles = "Customer,Provider")]
public class NotificationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public NotificationsController(AppDbContext db)
    {
        _db = db;
    }

    // ==============================
    // Get Current User ID
    // ==============================

    private int? GetCurrentUserId()
    {
        var value = User.FindFirst("sub")?.Value;

        if (!int.TryParse(value, out var userId) ||
            userId <= 0)
        {
            return null;
        }

        return userId;
    }

    // ==============================
    // Get Authorized Notifications
    // ==============================

    private IQueryable<Notification> GetUserNotifications(
        int userId)
    {
        var isProvider = User.IsInRole("Provider");
        var isCustomer = User.IsInRole("Customer");

        return _db.Notifications.Where(notification =>

            notification.UserId == userId &&

            (
                (isCustomer &&
                 notification.ProviderUserId == null)

                ||

                (isProvider &&
                 notification.ProviderUserId != null &&

                 _db.ProviderUsers.Any(providerUser =>
                     providerUser.Id ==
                         notification.ProviderUserId &&

                     providerUser.UserId == userId &&

                     providerUser.Status ==
                         AccountStatus.Active &&

                     providerUser.Provider.Status ==
                         AccountStatus.Active))
            )
        );
    }

    // ==============================
    // Get My Notifications
    // ==============================

    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] bool? isRead = null,

        [FromQuery, StringLength(100)]
        string? type = null,

        [FromQuery, Range(1, 10000000)]
        int page = 1,

        [FromQuery, Range(1, 100)]
        int pageSize = 25,

        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var query = GetUserNotifications(userId.Value)
            .AsNoTracking();

        // Count all unread notifications

        var unreadCount = await query
            .CountAsync(notification =>
                !notification.IsRead,
                cancellationToken);

        // Filter by read status

        if (isRead.HasValue)
        {
            query = query.Where(notification =>
                notification.IsRead == isRead.Value);
        }

        // Filter by notification type

        if (!string.IsNullOrWhiteSpace(type))
        {
            var notificationType = type
                .Trim()
                .ToLowerInvariant();

            query = query.Where(notification =>
                notification.Type == notificationType);
        }

        // Count matching notifications

        var total = await query
            .CountAsync(cancellationToken);

        // Get notifications

        var items = await query
            .OrderByDescending(notification =>
                notification.CreatedAt)
            .ThenByDescending(notification =>
                notification.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(notification => new
            {
                notification.Id,

                notification.Type,

                notification.Title,

                notification.Body,

                notification.DataJson,

                notification.IsRead,

                notification.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            total,

            unreadCount,

            page,

            pageSize,

            totalPages = (int)Math.Ceiling(
                (double)total / pageSize),

            items
        });
    }

    // ==============================
    // Get Unread Notifications Count
    // ==============================

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var unreadCount = await GetUserNotifications(
                userId.Value)
            .AsNoTracking()
            .CountAsync(notification =>
                !notification.IsRead,
                cancellationToken);

        return Ok(new
        {
            unreadCount
        });
    }

    // ==============================
    // Mark Notification As Read
    // ==============================

    [HttpPatch("{id:int:min(1)}/read")]
    public async Task<IActionResult> MarkAsRead(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var notification = await GetUserNotifications(
                userId.Value)
            .SingleOrDefaultAsync(item =>
                item.Id == id,
                cancellationToken);

        if (notification == null)
        {
            return NotFound(new
            {
                code = "notification_not_found"
            });
        }

        // Prevent unnecessary updates

        if (notification.IsRead)
        {
            return Ok(new
            {
                message = "Notification is already read",

                id = notification.Id,

                isRead = true,

                changed = false
            });
        }

        notification.IsRead = true;

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Notification marked as read",

            id = notification.Id,

            isRead = true,

            changed = true
        });
    }

    // ==============================
    // Mark All Notifications As Read
    // ==============================

    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllAsRead(
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var updatedCount = await GetUserNotifications(
                userId.Value)
            .Where(notification =>
                !notification.IsRead)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    notification => notification.IsRead,
                    true),
                cancellationToken);

        return Ok(new
        {
            message = "All notifications marked as read",

            updatedCount
        });
    }
}