using CouponBook.Business.Auth;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Business.Dashboard;

// ==============================
// Provider Dashboard DTOs
// ==============================

public record ProviderUsageDto(
    int RedemptionId,
    int VoucherId,
    string VoucherTitle,
    DateTime RedeemedAt);

public record ProviderDashboardDto(
    int ProviderId,
    string ProviderName,
    string LogoUrl,
    string Period,
    DateTime? FromUtc,
    DateTime ToUtc,
    int TotalUses,
    int Page,
    int PageSize,
    int TotalPages,
    List<ProviderUsageDto> UsageHistory);

// ==============================
// Provider Dashboard Interface
// ==============================

public interface IProviderDashboardService
{
    Task<ServiceResult<ProviderDashboardDto>>
        GetDashboardAsync(
            int currentUserId,
            string period = "month",
            DateTimeOffset? fromUtc = null,
            DateTimeOffset? toUtc = null,
            int page = 1,
            int pageSize = 25,
            CancellationToken ct = default);
}

// ==============================
// Provider Dashboard Service
// ==============================

public class ProviderDashboardService
    : IProviderDashboardService
{
    private readonly AppDbContext _db;

    public ProviderDashboardService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<ProviderDashboardDto>>
        GetDashboardAsync(
            int currentUserId,
            string period = "month",
            DateTimeOffset? fromUtc = null,
            DateTimeOffset? toUtc = null,
            int page = 1,
            int pageSize = 25,
            CancellationToken ct = default)
    {
        // Get authenticated provider account

        var providerUser = await _db.ProviderUsers
            .AsNoTracking()
            .Where(p =>
                p.UserId == currentUserId &&
                p.Status == AccountStatus.Active &&
                p.User.Status == UserStatus.Active &&
                p.Provider.Status == AccountStatus.Active)
            .Select(p => new
            {
                p.Id,
                p.ProviderId,
                ProviderName = p.Provider.Name,
                LogoUrl = p.Provider.LogoUrl
            })
            .SingleOrDefaultAsync(ct);

        if (providerUser == null)
        {
            return ServiceResult<ProviderDashboardDto>
                .Fail("provider_access_denied");
        }

        // Validate pagination

        if (page < 1 || page > 10000000 ||
            pageSize < 1 || pageSize > 100)
        {
            return ServiceResult<ProviderDashboardDto>
                .Fail("invalid_pagination");
        }

        // ==============================
        // Date Filter
        // ==============================

        var nowUtc = DateTime.UtcNow;

        var timeZone = TimeZoneInfo
            .FindSystemTimeZoneById("Asia/Amman");

        var localNow = TimeZoneInfo
            .ConvertTimeFromUtc(nowUtc, timeZone);

        DateTime? startUtc = null;

        var endUtc = nowUtc;

        period = (period ?? "month")
            .Trim()
            .ToLowerInvariant();

        switch (period)
        {
            case "today":

                startUtc = TimeZoneInfo.ConvertTimeToUtc(
                    localNow.Date,
                    timeZone);

                break;

            case "week":

                var weekStart = localNow.Date.AddDays(
                    -(int)localNow.DayOfWeek);

                startUtc = TimeZoneInfo.ConvertTimeToUtc(
                    weekStart,
                    timeZone);

                break;

            case "month":

                var monthStart = new DateTime(
                    localNow.Year,
                    localNow.Month,
                    1);

                startUtc = TimeZoneInfo.ConvertTimeToUtc(
                    monthStart,
                    timeZone);

                break;

            case "all":

                startUtc = null;

                break;

            case "custom":

                if (!fromUtc.HasValue ||
                    !toUtc.HasValue ||
                    fromUtc.Value >= toUtc.Value)
                {
                    return ServiceResult<ProviderDashboardDto>
                        .Fail("invalid_date_range");
                }

                startUtc = fromUtc.Value.UtcDateTime;

                endUtc = toUtc.Value.UtcDateTime;

                break;

            default:

                return ServiceResult<ProviderDashboardDto>
                    .Fail("invalid_period");
        }

        // ==============================
        // Get Successful Redemptions
        // ==============================

        var query = _db.Redemptions
            .AsNoTracking()
            .Where(r =>
                r.ProviderId == providerUser.ProviderId &&
                r.ProviderUserId == providerUser.Id &&
                r.Status == RedemptionStatus.Used &&
                r.ReversedAt == null &&
                r.RedeemedAt <= endUtc);

        if (startUtc.HasValue)
        {
            query = query.Where(r =>
                r.RedeemedAt >= startUtc.Value);
        }

        // Total successful uses

        var totalUses = await query.CountAsync(ct);

        // ==============================
        // Usage History
        // ==============================

        var history = await query
            .OrderByDescending(r => r.RedeemedAt)
            .ThenByDescending(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ProviderUsageDto(
                r.Id,
                r.CustomerVoucher.VoucherId,
                r.CustomerVoucher.TitleSnapshot,
                r.RedeemedAt
            ))
            .ToListAsync(ct);

        // ==============================
        // Return Dashboard
        // ==============================

        var result = new ProviderDashboardDto(
            providerUser.ProviderId,
            providerUser.ProviderName,
            providerUser.LogoUrl,
            period,
            startUtc,
            endUtc,
            totalUses,
            page,
            pageSize,
            (int)Math.Ceiling(
                (double)totalUses / pageSize),
            history
        );

        return ServiceResult<ProviderDashboardDto>
            .Ok(result);
    }
}