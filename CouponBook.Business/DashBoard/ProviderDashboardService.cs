using System.Globalization;
using System.Net;
using System.Text;
using CouponBook.Business.Auth;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Business.Dashboard;

public record TimeSeriesPointDto(
    string Date,
    int Uses,
    decimal DiscountValue,
    decimal BillAmount);

public record OfferPerformanceDto(
    int VoucherId,
    string VoucherTitle,
    int UsesCount,
    int UniqueCustomers,
    decimal DiscountValue,
    decimal BillAmount);

public record BranchSummaryDto(
    int ProviderUserId,
    string StaffName,
    string UserType,
    int UsesCount,
    int UniqueCustomers,
    decimal DiscountValueGiven,
    decimal SalesBroughtByApp);

public record LatestRedemptionDto(
    int RedemptionId,
    DateTime RedeemedAt,
    string VoucherTitle,
    string CustomerFirstName,
    int ProviderUserId,
    decimal FaceValue,
    decimal? BillAmount);

public record WeekdayCountDto(
    string DayOfWeek,
    int Uses);

public record HourCountDto(
    int Hour,
    int Uses);

public record ProviderDashboardDto(
    int ProviderId,
    string Period,
    DateTime RangeStartUtc,
    DateTime RangeEndUtc,
    int VouchersSold,
    int TotalProviderQuota,
    double QuotaProgressPercent,
    int CustomersVisited,
    int TotalUses,
    double RedemptionRatePercent,
    int ExpectedVisitsRemaining,
    int ExpiringIn30DaysCount,
    int ReturningCustomersCount,
    decimal DiscountValueGiven,
    decimal SalesBroughtByApp,
    List<TimeSeriesPointDto> UsesOverTime,
    List<BranchSummaryDto> ByBranch,
    List<OfferPerformanceDto> ByOffer,
    List<LatestRedemptionDto> LatestUses,
    List<WeekdayCountDto> BusiestDays,
    List<HourCountDto> BusiestHours);

public record ProviderMonthlySummaryDto(
    int ProviderId,
    string ProviderName,
    int Year,
    int Month,
    DateTime MonthStartUtc,
    DateTime MonthEndUtc,
    int VouchersSold,
    int TotalProviderQuota,
    double QuotaProgressPercent,
    int CustomersVisited,
    int TotalUses,
    double RedemptionRatePercent,
    int ReturningCustomersCount,
    decimal DiscountValueGiven,
    decimal SalesBroughtByApp,
    List<OfferPerformanceDto> ByOffer,
    List<BranchSummaryDto> ByBranch);

public record PrintableSummaryFileDto(
    string FileName,
    string ContentType,
    byte[] ContentBytes);

public interface IProviderDashboardService
{
    Task<ServiceResult<ProviderDashboardDto>> GetDashboardAsync(
        int currentUserId,
        string? period = "month",
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        int? filterProviderUserId = null,
        CancellationToken ct = default);

    Task<ServiceResult<ProviderMonthlySummaryDto>>
        GetMonthlySummaryAsync(
            int currentUserId,
            int? year = null,
            int? month = null,
            int? filterProviderUserId = null,
            CancellationToken ct = default);

    Task<ServiceResult<PrintableSummaryFileDto>>
        GetMonthlySummaryPrintableAsync(
            int currentUserId,
            int? year = null,
            int? month = null,
            int? filterProviderUserId = null,
            CancellationToken ct = default);
}

public class ProviderDashboardService : IProviderDashboardService
{
    private readonly AppDbContext _db;

    public ProviderDashboardService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<ProviderDashboardDto>>
        GetDashboardAsync(
            int currentUserId,
            string? period = "month",
            DateTime? fromUtc = null,
            DateTime? toUtc = null,
            int? filterProviderUserId = null,
            CancellationToken ct = default)
    {
        var providerUser = await _db.ProviderUsers
            .AsNoTracking()
            .Include(pu => pu.Provider)
            .FirstOrDefaultAsync(
                pu => pu.UserId == currentUserId
                      && pu.Status == AccountStatus.Active,
                ct);

        if (providerUser is null ||
            providerUser.Provider is null ||
            providerUser.Provider.Status != AccountStatus.Active)
        {
            return ServiceResult<ProviderDashboardDto>
                .Fail("provider_access_denied");
        }

        var providerId = providerUser.ProviderId;
        var nowUtc = DateTime.UtcNow;

        var isMainAccount =
            providerUser.Type == ProviderUserType.Main;

        int? effectiveUserFilter = isMainAccount
            ? filterProviderUserId
            : providerUser.Id;

        var (normalizedPeriod, startUtc, endUtc) =
            ResolveDateRange(period, fromUtc, toUtc, nowUtc);

        var providerVouchers = await _db.Vouchers
            .AsNoTracking()
            .Where(v => v.ProviderId == providerId)
            .Select(v => new
            {
                v.Id,
                v.Title,
                v.ProviderQuota
            })
            .ToListAsync(ct);

        var totalQuota =
            providerVouchers.Sum(v => v.ProviderQuota);

        var voucherIds = providerVouchers
            .Select(v => v.Id)
            .ToList();

        var customerVouchersQuery = _db.CustomerVouchers
            .AsNoTracking()
            .Include(cv => cv.PurchasedBook)
            .Where(cv =>
                voucherIds.Contains(cv.VoucherId)
                && cv.PurchasedBook != null
                && cv.PurchasedBook.Status
                    != PurchasedBookStatus.Refunded);

        var vouchersSold =
            await customerVouchersQuery.CountAsync(ct);

        var quotaProgressPercent = totalQuota > 0
            ? Math.Round(
                Math.Min(
                    100.0,
                    (double)vouchersSold / totalQuota * 100.0),
                2)
            : 0.0;

        var activeRemainingVouchers =
            await customerVouchersQuery
                .Where(cv =>
                    cv.UsesRemaining > 0
                    && cv.Status != CustomerVoucherStatus.Used
                    && cv.ExpiresAt > nowUtc
                    && cv.PurchasedBook!.Status
                        == PurchasedBookStatus.Active
                    && cv.PurchasedBook.ExpiresAt > nowUtc)
                .Select(cv => new
                {
                    cv.UsesRemaining,
                    cv.ExpiresAt
                })
                .ToListAsync(ct);

        var expectedVisitsRemaining =
            activeRemainingVouchers.Sum(x => x.UsesRemaining);

        var in30DaysUtc = nowUtc.AddDays(30);

        var expiringIn30DaysCount =
            activeRemainingVouchers.Count(
                x => x.ExpiresAt <= in30DaysUtc);

        var redemptionsQuery = _db.Redemptions
            .AsNoTracking()
            .Include(r => r.ProviderUser)
                .ThenInclude(pu => pu.User)
            .Include(r => r.CustomerVoucher)
                .ThenInclude(cv => cv.PurchasedBook)
                    .ThenInclude(pb => pb.Owner)
            .Where(r =>
                r.ProviderId == providerId
                && r.Status == RedemptionStatus.Used
                && r.ReversedAt == null
                && r.RedeemedAt >= startUtc
                && r.RedeemedAt <= endUtc);

        if (effectiveUserFilter.HasValue)
        {
            redemptionsQuery = redemptionsQuery
                .Where(r =>
                    r.ProviderUserId == effectiveUserFilter.Value);
        }

        var periodRedemptions = await redemptionsQuery
            .OrderByDescending(r => r.RedeemedAt)
            .ToListAsync(ct);

        var totalUses = periodRedemptions.Count;

        var customersVisited = periodRedemptions
            .Select(r =>
                r.CustomerVoucher?.PurchasedBook?.OwnerUserId)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .Count();

        var redemptionRatePercent = vouchersSold > 0
            ? Math.Round(
                (double)customersVisited / vouchersSold * 100.0,
                2)
            : 0.0;

        var returningCustomersCount = periodRedemptions
            .Where(r =>
                r.CustomerVoucher != null
                && r.CustomerVoucher.UsageLimitSnapshot > 1
                && r.CustomerVoucher.PurchasedBook?.OwnerUserId
                    != null)
            .GroupBy(r => new
            {
                OwnerId = r.CustomerVoucher!
                    .PurchasedBook!.OwnerUserId!.Value,

                r.CustomerVoucherId
            })
            .Count(g => g.Count() > 1);

        var discountValueGiven = periodRedemptions
            .Sum(r => r.FaceValueSnapshot);

        var salesBroughtByApp = periodRedemptions
            .Sum(r => r.BillAmount ?? 0m);

        var usesOverTime = periodRedemptions
            .GroupBy(r => r.RedeemedAt.Date)
            .OrderBy(g => g.Key)
            .Select(g => new TimeSeriesPointDto(
                g.Key.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture),
                g.Count(),
                g.Sum(x => x.FaceValueSnapshot),
                g.Sum(x => x.BillAmount ?? 0m)))
            .ToList();

        // التجميع حسب الفرع / مستخدم الفرع
        // للحساب الرئيسي يرى كل الفروع، ولمستخدم الفرع يرى فرعه فقط

        var byBranch = periodRedemptions
            .GroupBy(r => new
            {
                r.ProviderUserId,

                StaffName = r.ProviderUser?.User?.FullName
                    ?? $"User #{r.ProviderUserId}",

                UserType = r.ProviderUser != null
                    ? r.ProviderUser.Type.ToString()
                    : string.Empty
            })
            .Select(g => new BranchSummaryDto(
                g.Key.ProviderUserId,
                g.Key.StaffName,
                g.Key.UserType,
                g.Count(),

                g.Select(x =>
                    x.CustomerVoucher?.PurchasedBook?.OwnerUserId)
                    .Where(id => id.HasValue)
                    .Select(id => id!.Value)
                    .Distinct()
                    .Count(),

                g.Sum(x => x.FaceValueSnapshot),
                g.Sum(x => x.BillAmount ?? 0m)))
            .OrderByDescending(x => x.UsesCount)
            .ToList();

        var voucherTitleMap = providerVouchers
            .ToDictionary(v => v.Id, v => v.Title);

        var byOffer = periodRedemptions
            .Where(r => r.CustomerVoucher != null)
            .GroupBy(r => r.CustomerVoucher!.VoucherId)
            .Select(g => new OfferPerformanceDto(
                g.Key,

                voucherTitleMap.TryGetValue(
                    g.Key,
                    out var title)
                    ? title
                    : g.First().CustomerVoucher!.TitleSnapshot,

                g.Count(),

                g.Select(x =>
                    x.CustomerVoucher!.PurchasedBook?.OwnerUserId)
                    .Where(id => id.HasValue)
                    .Select(id => id!.Value)
                    .Distinct()
                    .Count(),

                g.Sum(x => x.FaceValueSnapshot),
                g.Sum(x => x.BillAmount ?? 0m)))
            .OrderByDescending(x => x.UsesCount)
            .ToList();

        var latestUses = periodRedemptions
            .Take(20)
            .Select(r =>
            {
                var fullName =
                    r.CustomerVoucher?
                        .PurchasedBook?
                        .Owner?
                        .FullName?
                        .Trim()
                    ?? string.Empty;

                var firstName = fullName
                    .Split(
                        ' ',
                        StringSplitOptions.RemoveEmptyEntries)
                    .FirstOrDefault()
                    ?? string.Empty;

                var offerTitle =
                    !string.IsNullOrWhiteSpace(
                        r.CustomerVoucher?.TitleSnapshot)
                    ? r.CustomerVoucher!.TitleSnapshot
                    : (voucherTitleMap.TryGetValue(
                        r.CustomerVoucher?.VoucherId ?? 0,
                        out var t)
                        ? t
                        : string.Empty);

                return new LatestRedemptionDto(
                    r.Id,
                    r.RedeemedAt,
                    offerTitle,
                    firstName,
                    r.ProviderUserId,
                    r.FaceValueSnapshot,
                    r.BillAmount);
            })
            .ToList();

        var busiestDays = periodRedemptions
            .GroupBy(r => r.RedeemedAt.DayOfWeek)
            .OrderBy(g => g.Key)
            .Select(g => new WeekdayCountDto(
                g.Key.ToString(),
                g.Count()))
            .ToList();

        var busiestHours = periodRedemptions
            .GroupBy(r => r.RedeemedAt.Hour)
            .OrderBy(g => g.Key)
            .Select(g => new HourCountDto(
                g.Key,
                g.Count()))
            .ToList();

        return ServiceResult<ProviderDashboardDto>
            .Ok(new ProviderDashboardDto(
                providerId,
                normalizedPeriod,
                startUtc,
                endUtc,
                vouchersSold,
                totalQuota,
                quotaProgressPercent,
                customersVisited,
                totalUses,
                redemptionRatePercent,
                expectedVisitsRemaining,
                expiringIn30DaysCount,
                returningCustomersCount,
                discountValueGiven,
                salesBroughtByApp,
                usesOverTime,
                byBranch,
                byOffer,
                latestUses,
                busiestDays,
                busiestHours));
    }

    public async Task<ServiceResult<ProviderMonthlySummaryDto>>
        GetMonthlySummaryAsync(
            int currentUserId,
            int? year = null,
            int? month = null,
            int? filterProviderUserId = null,
            CancellationToken ct = default)
    {
        var providerUser = await _db.ProviderUsers
            .AsNoTracking()
            .Include(pu => pu.Provider)
            .FirstOrDefaultAsync(
                pu => pu.UserId == currentUserId
                      && pu.Status == AccountStatus.Active,
                ct);

        if (providerUser is null ||
            providerUser.Provider is null ||
            providerUser.Provider.Status != AccountStatus.Active)
        {
            return ServiceResult<ProviderMonthlySummaryDto>
                .Fail("provider_access_denied");
        }

        var nowUtc = DateTime.UtcNow;

        var targetYear = year is >= 2020 and <= 2100
            ? year.Value
            : nowUtc.Year;

        var targetMonth = month is >= 1 and <= 12
            ? month.Value
            : nowUtc.Month;

        var monthStartUtc = new DateTime(
            targetYear,
            targetMonth,
            1,
            0,
            0,
            0,
            DateTimeKind.Utc);

        var monthEndUtc = monthStartUtc
            .AddMonths(1)
            .AddTicks(-1);

        var dashRes = await GetDashboardAsync(
            currentUserId,
            period: "custom",
            fromUtc: monthStartUtc,
            toUtc: monthEndUtc,
            filterProviderUserId: filterProviderUserId,
            ct: ct);

        if (!dashRes.Succeeded || dashRes.Value is null)
        {
            return ServiceResult<ProviderMonthlySummaryDto>
                .Fail(dashRes.ErrorCode ?? "monthly_summary_error");
        }

        var d = dashRes.Value;

        return ServiceResult<ProviderMonthlySummaryDto>
            .Ok(new ProviderMonthlySummaryDto(
                providerUser.ProviderId,
                providerUser.Provider.Name,
                targetYear,
                targetMonth,
                monthStartUtc,
                monthEndUtc,
                d.VouchersSold,
                d.TotalProviderQuota,
                d.QuotaProgressPercent,
                d.CustomersVisited,
                d.TotalUses,
                d.RedemptionRatePercent,
                d.ReturningCustomersCount,
                d.DiscountValueGiven,
                d.SalesBroughtByApp,
                d.ByOffer,
                d.ByBranch));
    }

    public async Task<ServiceResult<PrintableSummaryFileDto>>
        GetMonthlySummaryPrintableAsync(
            int currentUserId,
            int? year = null,
            int? month = null,
            int? filterProviderUserId = null,
            CancellationToken ct = default)
    {
        var summaryRes = await GetMonthlySummaryAsync(
            currentUserId,
            year,
            month,
            filterProviderUserId,
            ct);

        if (!summaryRes.Succeeded || summaryRes.Value is null)
        {
            return ServiceResult<PrintableSummaryFileDto>
                .Fail(summaryRes.ErrorCode ?? "monthly_summary_error");
        }

        var s = summaryRes.Value;

        var sb = new StringBuilder();

        sb.AppendLine("<!DOCTYPE html>");

        sb.AppendLine("<html lang=\"ar\" dir=\"rtl\">");

        sb.AppendLine(
            "<head><meta charset=\"utf-8\" /><title>Monthly Summary</title>");

        sb.AppendLine("<style>body{font-family:Arial,sans-serif;padding:24px;color:#111}table{width:100%;border-collapse:collapse;margin-top:16px}th,td{border:1px solid #ccc;padding:8px;text-align:right}h1,h2{margin:0 0 12px}</style>");

        sb.AppendLine("</head><body>");

        sb.AppendLine($"<h1>الملخص الشهري للمزوّد: {WebUtility.HtmlEncode(s.ProviderName)}</h1>");

        sb.AppendLine($"<p>الشهر: {s.Year:D4}-{s.Month:D2}</p>");

        sb.AppendLine("<table>");

        sb.AppendLine($"<tr><th>القسائم المباعة / الحصة</th><td>{s.VouchersSold} / {s.TotalProviderQuota} ({s.QuotaProgressPercent}%)</td></tr>");

        sb.AppendLine($"<tr><th>العملاء الزائرون</th><td>{s.CustomersVisited}</td></tr>");

        sb.AppendLine($"<tr><th>إجمالي الاستخدامات</th><td>{s.TotalUses}</td></tr>");

        sb.AppendLine($"<tr><th>نسبة الاسترداد</th><td>{s.RedemptionRatePercent}%</td></tr>");

        sb.AppendLine($"<tr><th>العملاء العائدون</th><td>{s.ReturningCustomersCount}</td></tr>");

        sb.AppendLine($"<tr><th>قيمة الخصومات الممنوحة</th><td>{s.DiscountValueGiven:F2} JOD</td></tr>");

        sb.AppendLine($"<tr><th>مبيعات الفواتير المسجلة</th><td>{s.SalesBroughtByApp:F2} JOD</td></tr>");

        sb.AppendLine("</table>");

        sb.AppendLine("<h2>الأداء حسب العرض</h2><table><thead><tr><th>العرض</th><th>الاستخدامات</th><th>العملاء</th><th>قيمة الخصم</th></tr></thead><tbody>");

        foreach (var o in s.ByOffer)
        {
            sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(o.VoucherTitle)}</td><td>{o.UsesCount}</td><td>{o.UniqueCustomers}</td><td>{o.DiscountValue:F2}</td></tr>");
        }

        sb.AppendLine("</tbody></table></body></html>");

        var bytes = new UTF8Encoding(
            encoderShouldEmitUTF8Identifier: true)
            .GetBytes(sb.ToString());

        var fileName =
            $"provider_{s.ProviderId}_summary_{s.Year:D4}_{s.Month:D2}.html";

        return ServiceResult<PrintableSummaryFileDto>
            .Ok(new PrintableSummaryFileDto(
                fileName,
                "text/html; charset=utf-8",
                bytes));
    }

    private static (
        string Period,
        DateTime StartUtc,
        DateTime EndUtc)
        ResolveDateRange(
            string? period,
            DateTime? fromUtc,
            DateTime? toUtc,
            DateTime nowUtc)
    {
        var key = (period ?? "month")
            .Trim()
            .ToLowerInvariant();

        if (key == "custom" &&
            fromUtc.HasValue &&
            toUtc.HasValue)
        {
            var start = fromUtc.Value <= toUtc.Value
                ? fromUtc.Value
                : toUtc.Value;

            var end = fromUtc.Value <= toUtc.Value
                ? toUtc.Value
                : fromUtc.Value;

            return ("custom", start, end);
        }

        return key switch
        {
            "today" => (
                "today",
                nowUtc.Date,
                nowUtc),

            "week" => (
                "week",
                nowUtc.Date.AddDays(-6),
                nowUtc),

            _ => (
                "month",
                nowUtc.Date.AddDays(-29),
                nowUtc)
        };
    }
}