using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

[ApiController]
[Route("api/admin/employees")]
[Authorize(Roles = "Admin")]
public class AdminEmployeesController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminEmployeesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPut("{userId:int}/providers/{providerId:int}")]
    public async Task<IActionResult> AssignEmployee(
    int userId,
    int providerId,
    CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var adminId))
        {
            return Forbid();
        }

        var isActiveAdmin = await _db.Users.AnyAsync(
            user => user.Id == adminId && user.IsAdmin && user.Status == UserStatus.Active,
            cancellationToken);

        if (!isActiveAdmin)
        {
            return Forbid();
        }

        await using var transaction =
             await _db.Database.BeginTransactionAsync(cancellationToken);

        var providers = await _db.Providers
            .FromSqlInterpolated(
                $"SELECT * FROM \"Providers\" WHERE \"Id\" = {providerId} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var provider = providers.SingleOrDefault();

        if (provider is null)
        {
            return NotFound(new { code = "provider_not_found" });
        }

        if (provider.Status != AccountStatus.Active)
        {
            return Conflict(new { code = "provider_inactive" });
        }


        // Serialize assignment requests for the same account.
        var users = await _db.Users
            .FromSqlInterpolated(
                $"SELECT * FROM \"Users\" WHERE \"Id\" = {userId} FOR UPDATE")
            .ToListAsync(cancellationToken);

        var user = users.SingleOrDefault();

        if (user is null)
        {
            return NotFound(new { code = "user_not_found" });
        }

        if (user.Status == UserStatus.Blocked)
        {
            return Conflict(new { code = "user_blocked" });
        }

        var assignment = await _db.ProviderUsers.SingleOrDefaultAsync(
            x => x.UserId == userId, cancellationToken);

        if (assignment is not null && assignment.ProviderId != provider.Id)
        {
            return Conflict(new { code = "employee_already_assigned" });
        }

        var managerExists = await _db.ProviderUsers.AnyAsync(
            x => x.ProviderId == provider.Id
             && x.UserId != user.Id
             && x.Status == AccountStatus.Active,
             cancellationToken);

        if (managerExists)
        {
            return Conflict(new
            {
                code = "provider_already_has_manager"
            });
        }

        if (assignment is null)
        {
            assignment = new ProviderUser
            {
                UserId = user.Id,
                ProviderId = provider.Id,
                Type = ProviderUserType.Branch
            };

            _db.ProviderUsers.Add(assignment);
        }

        assignment.Status = AccountStatus.Active;
        user.IsCustomer = true;

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            userId = user.Id,
            providerId = assignment.ProviderId,
            isCustomer = user.IsCustomer,
            isProvider = true
        });
    }
}