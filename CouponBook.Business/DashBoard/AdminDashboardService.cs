using System.Globalization;
using CouponBook.Business.Auth;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Business.Dashboard;

public record AdminSalesTimeSeriesDto(
    string Date,
    int BooksSold,
    decimal Revenue,
    decimal PromoDiscount,
    int Uses);

public record BookSalesSummaryDto(
    int BookId,
    string BookTitle,
    int BooksSold,
    decimal Revenue,
    decimal PromoDiscount);

public record TopProviderSummaryDto(
    int ProviderId,
    string ProviderName,
    int UsesCount,
    decimal DiscountValueGiven,
    decimal BillAmountTotal);

public record AdminDashboardDto(
    string Period,
    DateTime RangeStartUtc,
    DateTime RangeEndUtc,
    int BooksSold,
    decimal Revenue,
    int GiftsCount,
    int ClaimedGiftsCount,
    decimal PromoCodeDiscounts,
    int TotalUses,
    int ActiveProvidersCount,
    List<BookSalesSummaryDto> SalesByBook,
    List<TopProviderSummaryDto> TopProviders,
    List<AdminSalesTimeSeriesDto> SalesOverTime);

public interface IAdminDashboardService
{
    Task<ServiceResult<AdminDashboardDto>> GetDashboardAsync(
        string? period = "month",
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken ct = default);
}

public class AdminDashboardService : IAdminDashboardService
{
    private readonly AppDbContext _db;

    public AdminDashboardService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<AdminDashboardDto>> GetDashboardAsync(
        string? period = "month",
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken ct = default)
    {
        var nowUtc = DateTime.UtcNow;
        var (normalizedPeriod, startUtc, endUtc) = ResolveDateRange(period, fromUtc, toUtc, nowUtc);

        // الطلبات المدفوعة ضمن الفترة
        var paidOrders = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Book)
            .Where(o => o.Status == OrderStatus.Paid
                        && (o.PaidAt ?? o.CreatedAt) >= startUtc
                        && (o.PaidAt ?? o.CreatedAt) <= endUtc)
            .ToListAsync(ct);

        var paidOrderIds = paidOrders.Select(o => o.Id).ToHashSet();

        // الدفاتر المباعة المرتبطة بالطلبات المدفوعة (أو المشتراة ضمن الفترة وغير المستردة)
        var purchasedBooks = await _db.PurchasedBooks
            .AsNoTracking()
            .Include(pb => pb.Book)
            .Where(pb => pb.Status != PurchasedBookStatus.Refunded
                         && (paidOrderIds.Contains(pb.OrderId)
                             || (pb.PurchasedAt >= startUtc && pb.PurchasedAt <= endUtc)))
            .ToListAsync(ct);

        var booksSold = purchasedBooks.Count > 0 ? purchasedBooks.Count : paidOrders.Count;
        var revenue = paidOrders.Sum(o => o.Amount);
        var promoCodeDiscounts = paidOrders.Sum(o => o.DiscountAmount);

        // الهدايا ضمن الفترة
        var giftsInPeriod = await _db.Gifts
            .AsNoTracking()
            .Where(g => g.SentAt >= startUtc && g.SentAt <= endUtc)
            .ToListAsync(ct);

        var giftsCount = giftsInPeriod.Count > 0
            ? giftsInPeriod.Count
            : paidOrders.Count(o => o.IsGift);

        var claimedGiftsCount = giftsInPeriod.Count(g => g.Status == GiftStatus.Claimed);

        // عمليات الاسترداد الفعالة ضمن الفترة
        var redemptionsInPeriod = await _db.Redemptions
            .AsNoTracking()
            .Include(r => r.Provider)
            .Where(r => r.Status == RedemptionStatus.Used
                        && r.ReversedAt == null
                        && r.RedeemedAt >= startUtc
                        && r.RedeemedAt <= endUtc)
            .ToListAsync(ct);

        var totalUses = redemptionsInPeriod.Count;

        // المزوّدون النشطون وأفضل المزوّدين
        var activeProvidersCount = await _db.Providers
            .AsNoTracking()
            .CountAsync(p => p.Status == AccountStatus.Active, ct);

        var topProviders = redemptionsInPeriod
            .GroupBy(r => new
            {
                r.ProviderId,
                ProviderName = r.Provider != null ? r.Provider.Name : string.Empty
            })
            .Select(g => new TopProviderSummaryDto(
                g.Key.ProviderId,
                g.Key.ProviderName,
                g.Count(),
                g.Sum(x => x.FaceValueSnapshot),
                g.Sum(x => x.BillAmount ?? 0m)))
            .OrderByDescending(x => x.UsesCount)
            .ThenByDescending(x => x.DiscountValueGiven)
            .Take(10)
            .ToList();

        // المبيعات حسب الدفتر
        var salesByBook = paidOrders
            .GroupBy(o => new
            {
                o.BookId,
                BookTitle = o.Book != null ? o.Book.Title : string.Empty
            })
            .Select(g => new BookSalesSummaryDto(
                g.Key.BookId,
                g.Key.BookTitle,
                g.Count(),
                g.Sum(x => x.Amount),
                g.Sum(x => x.DiscountAmount)))
            .OrderByDescending(x => x.Revenue)
            .ToList();

        // السلسلة الزمنية للمبيعات والاستخدامات
        var allDates = paidOrders.Select(o => (o.PaidAt ?? o.CreatedAt).Date)
            .Concat(redemptionsInPeriod.Select(r => r.RedeemedAt.Date))
            .Distinct()
            .OrderBy(d => d)
            .ToList();

        var salesOverTime = allDates
            .Select(d =>
            {
                var dayOrders = paidOrders.Where(o => (o.PaidAt ?? o.CreatedAt).Date == d).ToList();
                var dayUses = redemptionsInPeriod.Count(r => r.RedeemedAt.Date == d);

                return new AdminSalesTimeSeriesDto(
                    d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    dayOrders.Count,
                    dayOrders.Sum(x => x.Amount),
                    dayOrders.Sum(x => x.DiscountAmount),
                    dayUses);
            })
            .ToList();

        return ServiceResult<AdminDashboardDto>.Ok(new AdminDashboardDto(
            normalizedPeriod,
            startUtc,
            endUtc,
            booksSold,
            revenue,
            giftsCount,
            claimedGiftsCount,
            promoCodeDiscounts,
            totalUses,
            activeProvidersCount,
            salesByBook,
            topProviders,
            salesOverTime));
    }

    private static (string Period, DateTime StartUtc, DateTime EndUtc) ResolveDateRange(
        string? period,
        DateTime? fromUtc,
        DateTime? toUtc,
        DateTime nowUtc)
    {
        var key = (period ?? "month").Trim().ToLowerInvariant();
        if (key == "custom" && fromUtc.HasValue && toUtc.HasValue)
        {
            var start = fromUtc.Value <= toUtc.Value ? fromUtc.Value : toUtc.Value;
            var end = fromUtc.Value <= toUtc.Value ? toUtc.Value : fromUtc.Value;
            return ("custom", start, end);
        }

        return key switch
        {
            "today" => ("today", nowUtc.Date, nowUtc),
            "week" => ("week", nowUtc.Date.AddDays(-6), nowUtc),
            _ => ("month", nowUtc.Date.AddDays(-29), nowUtc)
        };
    }
}