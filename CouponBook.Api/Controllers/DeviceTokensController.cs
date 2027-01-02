using System.ComponentModel.DataAnnotations;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

public record RegisterDeviceTokenRequest(
    [Required, StringLength(4096)] string Token,
    [Required, StringLength(20)] string Platform);

public record UnregisterDeviceTokenRequest(
    [Required, StringLength(4096)] string Token);

[ApiController]
[Route("api/device-tokens")]
[Authorize(Roles = "Customer,Provider")]
public class DeviceTokensController : ControllerBase
{
    private readonly AppDbContext _db;

    public DeviceTokensController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterDeviceTokenRequest input,
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(
                User.FindFirst("sub")?.Value,
                out var userId) || userId <= 0)
        {
            return Unauthorized();
        }

        var token = input.Token?.Trim();
        var platform = input.Platform?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(token))
        {
            return BadRequest(new
            {
                code = "device_token_required"
            });
        }

        if (platform != "android" &&
            platform != "ios" &&
            platform != "web")
        {
            return BadRequest(new
            {
                code = "invalid_device_platform"
            });
        }

        var isActive = await _db.Users
            .AnyAsync(u =>
                u.Id == userId &&
                u.Status == UserStatus.Active,
                cancellationToken);

        if (!isActive)
        {
            return Forbid();
        }

        var now = DateTime.UtcNow;

        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO "DeviceTokens"
            (
                "UserId",
                "Token",
                "Platform",
                "CreatedAt"
            )
            VALUES
            (
                {userId},
                {token},
                {platform},
                {now}
            )
            ON CONFLICT ("Token")
            DO UPDATE SET
                "UserId" = EXCLUDED."UserId",
                "Platform" = EXCLUDED."Platform",
                "CreatedAt" = EXCLUDED."CreatedAt"
            """,
            cancellationToken);

        return Ok(new
        {
            message = "Device registered successfully",
            platform
        });
    }

    [HttpPost("unregister")]
    public async Task<IActionResult> Unregister(
        [FromBody] UnregisterDeviceTokenRequest input,
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(
                User.FindFirst("sub")?.Value,
                out var userId) || userId <= 0)
        {
            return Unauthorized();
        }

        var token = input.Token?.Trim();

        if (string.IsNullOrWhiteSpace(token))
        {
            return BadRequest(new
            {
                code = "device_token_required"
            });
        }

        await _db.DeviceTokens
            .Where(d =>
                d.UserId == userId &&
                d.Token == token)
            .ExecuteDeleteAsync(cancellationToken);

        return Ok(new
        {
            message = "Device unregistered successfully"
        });
    }
}