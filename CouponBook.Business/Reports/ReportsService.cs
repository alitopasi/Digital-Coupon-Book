using System.Globalization;
using System.Text;
using CouponBook.Business.Auth;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Business.Reports;

public record SalesReportRowDto(
    int OrderId,
    DateTime PaidAtUtc,
    int BuyerUserId,
    string BuyerName,
    string BuyerPhone,
    int BookId,
    string BookTitle,
    bool IsGift,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal Amount,
    string Currency,
    string PaymentMethod);

public record GiftReportRowDto(
    int GiftId,
    int OrderId,
    DateTime SentAtUtc,
    DateTime? ClaimedAtUtc,
    string Status,
    int SenderUserId,
    string SenderName,
    int? RecipientUserId,
    string RecipientName,
    string RecipientMobile,
    int BookId,
    string BookTitle,
    string? Message);

public record ProviderUsesReportRowDto(
    int ProviderId,
    string ProviderName,
    string Status,
    int UsesCount,
    int UniqueCustomersCount,
    decimal DiscountValueGiven,
    decimal BillAmountTotal);

public record BookUsesReportRowDto(
    int BookId,
    string BookTitle,
    int BooksSoldCount,
    int UsesCount,
    decimal DiscountValueGiven,
    decimal RevenueTotal);

public record CustomerReportRowDto(
    int UserId,
    string FullName,
    string PhoneNumber,
    string Status,
    DateTime CreatedAtUtc,
    decimal TotalSavings,
    int PurchasedBooksCount,
    int RedemptionsCount);

public record DailyReconciliationRowDto(
    int PaymentId,
    int OrderId,
    string? GatewayReference,
    DateTime PaymentCreatedAtUtc,
    DateTime? PaidAtUtc,
    decimal PaymentAmount,
    decimal OrderAmount,
    string PaymentStatus,
    string OrderStatus,
    string ReconciliationStatus);

public record CsvExportFileDto(
    string FileName,
    string ContentType,
    byte[] ContentBytes);

public interface IReportsService
{
    Task<ServiceResult<List<SalesReportRowDto>>> GetSalesReportAsync(
        string? period = "month", DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default);

    Task<ServiceResult<List<GiftReportRowDto>>> GetGiftsReportAsync(
        string? period = "month", DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default);

    Task<ServiceResult<List<ProviderUsesReportRowDto>>> GetUsesByProviderReportAsync(
        string? period = "month", DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default);

    Task<ServiceResult<List<BookUsesReportRowDto>>> GetUsesByBookReportAsync(
        string? period = "month", DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default);

    Task<ServiceResult<List<CustomerReportRowDto>>> GetCustomersReportAsync(
        string? period = "all", DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default);

    Task<ServiceResult<List<DailyReconciliationRowDto>>> GetDailyReconciliationAsync(
        DateTime? dateUtc = null, CancellationToken ct = default);

    Task<ServiceResult<CsvExportFileDto>> ExportCsvAsync(
        string reportType, string? period = "month", DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default);
}

public class ReportsService : IReportsService
{
    private readonly AppDbContext _db;

    public ReportsService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<List<SalesReportRowDto>>> GetSalesReportAsync(
        string? period = "month", DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default)
    {
        var (startUtc, endUtc) = ResolveDateRange(period, fromUtc, toUtc, DateTime.UtcNow);

        var rows = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Buyer)
            .Include(o => o.Book)
            .Where(o => o.Status == OrderStatus.Paid
                        && (o.PaidAt ?? o.CreatedAt) >= startUtc
                        && (o.PaidAt ?? o.CreatedAt) <= endUtc)
            .OrderByDescending(o => o.PaidAt ?? o.CreatedAt)
            .Select(o => new SalesReportRowDto(
                o.Id,
                o.PaidAt ?? o.CreatedAt,
                o.BuyerUserId,
                o.Buyer != null ? o.Buyer.FullName : string.Empty,
                o.Buyer != null ? (o.Buyer.PhoneNumber ?? string.Empty) : string.Empty,
                o.BookId,
                o.Book != null ? o.Book.Title : string.Empty,
                o.IsGift,
                o.Subtotal,
                o.DiscountAmount,
                o.Amount,
                o.Currency,
                o.PaymentMethod))
            .ToListAsync(ct);

        return ServiceResult<List<SalesReportRowDto>>.Ok(rows);
    }

    public async Task<ServiceResult<List<GiftReportRowDto>>> GetGiftsReportAsync(
        string? period = "month", DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default)
    {
        var (startUtc, endUtc) = ResolveDateRange(period, fromUtc, toUtc, DateTime.UtcNow);

        var rows = await _db.Gifts
            .AsNoTracking()
            .Include(g => g.Sender)
            .Include(g => g.Recipient)
            .Include(g => g.Order)
                .ThenInclude(o => o.Book)
            .Where(g => g.SentAt >= startUtc && g.SentAt <= endUtc)
            .OrderByDescending(g => g.SentAt)
            .Select(g => new GiftReportRowDto(
                g.Id,
                g.OrderId,
                g.SentAt,
                g.ClaimedAt,
                g.Status.ToString(),
                g.SenderUserId,
                g.Sender != null ? g.Sender.FullName : string.Empty,
                g.RecipientUserId,
                g.Recipient != null ? g.Recipient.FullName : string.Empty,
                g.RecipientMobile,
                g.Order != null ? g.Order.BookId : 0,
                g.Order != null && g.Order.Book != null ? g.Order.Book.Title : string.Empty,
                g.Message))
            .ToListAsync(ct);

        return ServiceResult<List<GiftReportRowDto>>.Ok(rows);
    }

    public async Task<ServiceResult<List<ProviderUsesReportRowDto>>> GetUsesByProviderReportAsync(
        string? period = "month", DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default)
    {
        var (startUtc, endUtc) = ResolveDateRange(period, fromUtc, toUtc, DateTime.UtcNow);

        var redemptions = await _db.Redemptions
            .AsNoTracking()
            .Include(r => r.Provider)
            .Include(r => r.CustomerVoucher)
                .ThenInclude(cv => cv.PurchasedBook)
            .Where(r => r.Status == RedemptionStatus.Used
                        && r.ReversedAt == null
                        && r.RedeemedAt >= startUtc
                        && r.RedeemedAt <= endUtc)
            .ToListAsync(ct);

        var rows = redemptions
            .GroupBy(r => new
            {
                r.ProviderId,
                ProviderName = r.Provider != null ? r.Provider.Name : string.Empty,
                Status = r.Provider != null ? r.Provider.Status.ToString() : string.Empty
            })
            .Select(g => new ProviderUsesReportRowDto(
                g.Key.ProviderId,
                g.Key.ProviderName,
                g.Key.Status,
                g.Count(),
                g.Select(x => x.CustomerVoucher?.PurchasedBook?.OwnerUserId)
                    .Where(id => id.HasValue)
                    .Select(id => id!.Value)
                    .Distinct()
                    .Count(),
                g.Sum(x => x.FaceValueSnapshot),
                g.Sum(x => x.BillAmount ?? 0m)))
            .OrderByDescending(x => x.UsesCount)
            .ToList();

        return ServiceResult<List<ProviderUsesReportRowDto>>.Ok(rows);
    }

    public async Task<ServiceResult<List<BookUsesReportRowDto>>> GetUsesByBookReportAsync(
        string? period = "month", DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default)
    {
        var (startUtc, endUtc) = ResolveDateRange(period, fromUtc, toUtc, DateTime.UtcNow);

        var books = await _db.Books
            .AsNoTracking()
            .Select(b => new { b.Id, b.Title })
            .ToListAsync(ct);

        var soldBooks = await _db.PurchasedBooks
            .AsNoTracking()
            .Include(pb => pb.Order)
            .Where(pb => pb.Status != PurchasedBookStatus.Refunded
                         && pb.PurchasedAt >= startUtc
                         && pb.PurchasedAt <= endUtc)
            .ToListAsync(ct);

        var redemptions = await _db.Redemptions
            .AsNoTracking()
            .Include(r => r.CustomerVoucher)
                .ThenInclude(cv => cv.PurchasedBook)
            .Where(r => r.Status == RedemptionStatus.Used
                        && r.ReversedAt == null
                        && r.RedeemedAt >= startUtc
                        && r.RedeemedAt <= endUtc)
            .ToListAsync(ct);

        var bookTitleMap = books.ToDictionary(b => b.Id, b => b.Title);
        var allBookIds = books.Select(b => b.Id)
            .Concat(soldBooks.Select(pb => pb.BookId))
            .Concat(redemptions.Where(r => r.CustomerVoucher?.PurchasedBook != null)
                .Select(r => r.CustomerVoucher!.PurchasedBook!.BookId))
            .Distinct()
            .ToList();

        var rows = allBookIds
            .Select(bookId =>
            {
                var bookSoldList = soldBooks.Where(pb => pb.BookId == bookId).ToList();
                var bookUsesList = redemptions
                    .Where(r => r.CustomerVoucher?.PurchasedBook?.BookId == bookId)
                    .ToList();

                var revenue = bookSoldList
                    .Select(pb => pb.Order != null && pb.Order.Status == OrderStatus.Paid ? pb.Order.Amount : pb.PriceSnapshot)
                    .Sum();

                return new BookUsesReportRowDto(
                    bookId,
                    bookTitleMap.TryGetValue(bookId, out var title) ? title : string.Empty,
                    bookSoldList.Count,
                    bookUsesList.Count,
                    bookUsesList.Sum(x => x.FaceValueSnapshot),
                    revenue);
            })
            .OrderByDescending(x => x.UsesCount)
            .ThenByDescending(x => x.BooksSoldCount)
            .ToList();

        return ServiceResult<List<BookUsesReportRowDto>>.Ok(rows);
    }

    public async Task<ServiceResult<List<CustomerReportRowDto>>> GetCustomersReportAsync(
    string? period = "all",
    DateTime? fromUtc = null,
    DateTime? toUtc = null,
    CancellationToken ct = default)
    {
        var query = _db.Users
            .AsNoTracking()
            .Where(u => u.IsCustomer);

        if (!string.Equals(
            (period ?? "all").Trim(),
            "all",
            StringComparison.OrdinalIgnoreCase))
        {
            var (startUtc, endUtc) = ResolveDateRange(
                period, fromUtc, toUtc, DateTime.UtcNow);

            query = query.Where(u =>
                u.CreatedAt >= startUtc &&
                u.CreatedAt <= endUtc);
        }

        var customers = await query
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                Phone = u.PhoneNumber ?? string.Empty,
                Status = u.Status.ToString(),
                u.CreatedAt
            })
            .ToListAsync(ct);

        var customerIds = customers
            .Select(c => c.Id)
            .ToHashSet();

        var bookCountsByOwner = await _db.PurchasedBooks
            .AsNoTracking()
            .Where(pb => pb.OwnerUserId.HasValue
                         && customerIds.Contains(pb.OwnerUserId.Value)
                         && pb.Status != PurchasedBookStatus.Refunded)
            .GroupBy(pb => pb.OwnerUserId!.Value)
            .Select(g => new
            {
                OwnerId = g.Key,
                Count = g.Count()
            })
            .ToDictionaryAsync(x => x.OwnerId, x => x.Count, ct);

        var redemptionsByOwner = await _db.Redemptions
            .AsNoTracking()
            .Include(r => r.CustomerVoucher)
                .ThenInclude(cv => cv.PurchasedBook)
            .Where(r => r.Status == RedemptionStatus.Used
                        && r.ReversedAt == null
                        && r.CustomerVoucher != null
                        && r.CustomerVoucher.PurchasedBook != null
                        && r.CustomerVoucher.PurchasedBook.OwnerUserId.HasValue
                        && customerIds.Contains(
                            r.CustomerVoucher.PurchasedBook.OwnerUserId.Value))
            .GroupBy(r => r.CustomerVoucher!.PurchasedBook!.OwnerUserId!.Value)
            .Select(g => new
            {
                OwnerId = g.Key,
                Count = g.Count(),
                TotalSavings = g.Sum(r => r.FaceValueSnapshot)
            })
            .ToDictionaryAsync(x => x.OwnerId, x => x, ct);

        var rows = customers
            .Select(c =>
            {
                redemptionsByOwner.TryGetValue(c.Id, out var redemption);

                return new CustomerReportRowDto(
                    c.Id,
                    c.FullName,
                    c.Phone,
                    c.Status,
                    c.CreatedAt,
                    redemption?.TotalSavings ?? 0m,
                    bookCountsByOwner.TryGetValue(c.Id, out var bCount)
                        ? bCount : 0,
                    redemption?.Count ?? 0);
            })
            .ToList();

        return ServiceResult<List<CustomerReportRowDto>>.Ok(rows);
    }

    public async Task<ServiceResult<List<DailyReconciliationRowDto>>> GetDailyReconciliationAsync(
        DateTime? dateUtc = null, CancellationToken ct = default)
    {
        var targetDate = (dateUtc ?? DateTime.UtcNow).Date;
        var dayStart = targetDate;
        var dayEnd = targetDate.AddDays(1).AddTicks(-1);

        var payments = await _db.Payments
            .AsNoTracking()
            .Include(p => p.Order)
            .Where(p => (p.PaidAt ?? p.CreatedAt) >= dayStart && (p.PaidAt ?? p.CreatedAt) <= dayEnd)
            .OrderByDescending(p => p.PaidAt ?? p.CreatedAt)
            .ToListAsync(ct);

        var rows = payments.Select(p =>
        {
            var order = p.Order;
            var orderAmount = order?.Amount ?? 0m;
            var orderStatus = order?.Status.ToString() ?? "Missing";
            var paymentStatus = p.Status.ToString();

            string reconStatus;
            if (order is null)
                reconStatus = "MissingOrder";
            else if (p.Amount != order.Amount)
                reconStatus = "AmountMismatch";
            else if (p.Status == PaymentStatus.Paid && order.Status != OrderStatus.Paid && order.Status != OrderStatus.Refunded)
                reconStatus = "StatusMismatch";
            else
                reconStatus = "Matched";

            return new DailyReconciliationRowDto(
                p.Id,
                p.OrderId,
                p.GatewayReference,
                p.CreatedAt,
                p.PaidAt,
                p.Amount,
                orderAmount,
                paymentStatus,
                orderStatus,
                reconStatus);
        }).ToList();

        return ServiceResult<List<DailyReconciliationRowDto>>.Ok(rows);
    }

    public async Task<ServiceResult<CsvExportFileDto>> ExportCsvAsync(
        string reportType, string? period = "month", DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default)
    {
        var key = (reportType ?? string.Empty).Trim().ToLowerInvariant();
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmm", CultureInfo.InvariantCulture);

        string csvBody;
        string fileName;

        switch (key)
        {
            case "sales":
                {
                    var res = await GetSalesReportAsync(period, fromUtc, toUtc, ct);
                    if (!res.Succeeded || res.Value is null)
                        return ServiceResult<CsvExportFileDto>.Fail(res.ErrorCode ?? "report_error");

                    csvBody = BuildCsv(
                        ["OrderId", "PaidAtUtc", "BuyerUserId", "BuyerName", "BuyerPhone", "BookId", "BookTitle", "IsGift", "Subtotal", "DiscountAmount", "Amount", "Currency", "PaymentMethod"],
                        res.Value.Select(r => new[]
                        {
                        r.OrderId.ToString(CultureInfo.InvariantCulture),
                        r.PaidAtUtc.ToString("O", CultureInfo.InvariantCulture),
                        r.BuyerUserId.ToString(CultureInfo.InvariantCulture),
                        r.BuyerName,
                        r.BuyerPhone,
                        r.BookId.ToString(CultureInfo.InvariantCulture),
                        r.BookTitle,
                        r.IsGift.ToString(),
                        r.Subtotal.ToString(CultureInfo.InvariantCulture),
                        r.DiscountAmount.ToString(CultureInfo.InvariantCulture),
                        r.Amount.ToString(CultureInfo.InvariantCulture),
                        r.Currency,
                        r.PaymentMethod
                        }));
                    fileName = $"admin_sales_report_{stamp}.csv";
                    break;
                }
            case "gifts":
                {
                    var res = await GetGiftsReportAsync(period, fromUtc, toUtc, ct);
                    if (!res.Succeeded || res.Value is null)
                        return ServiceResult<CsvExportFileDto>.Fail(res.ErrorCode ?? "report_error");

                    csvBody = BuildCsv(
                        ["GiftId", "OrderId", "SentAtUtc", "ClaimedAtUtc", "Status", "SenderUserId", "SenderName", "RecipientUserId", "RecipientName", "RecipientMobile", "BookId", "BookTitle", "Message"],
                        res.Value.Select(r => new[]
                        {
                        r.GiftId.ToString(CultureInfo.InvariantCulture),
                        r.OrderId.ToString(CultureInfo.InvariantCulture),
                        r.SentAtUtc.ToString("O", CultureInfo.InvariantCulture),
                        r.ClaimedAtUtc?.ToString("O", CultureInfo.InvariantCulture) ?? string.Empty,
                        r.Status,
                        r.SenderUserId.ToString(CultureInfo.InvariantCulture),
                        r.SenderName,
                        r.RecipientUserId?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                        r.RecipientName,
                        r.RecipientMobile,
                        r.BookId.ToString(CultureInfo.InvariantCulture),
                        r.BookTitle,
                        r.Message ?? string.Empty
                        }));
                    fileName = $"admin_gifts_report_{stamp}.csv";
                    break;
                }
            case "uses-by-provider":
            case "providers":
                {
                    var res = await GetUsesByProviderReportAsync(period, fromUtc, toUtc, ct);
                    if (!res.Succeeded || res.Value is null)
                        return ServiceResult<CsvExportFileDto>.Fail(res.ErrorCode ?? "report_error");

                    csvBody = BuildCsv(
                        ["ProviderId", "ProviderName", "Status", "UsesCount", "UniqueCustomersCount", "DiscountValueGiven", "BillAmountTotal"],
                        res.Value.Select(r => new[]
                        {
                        r.ProviderId.ToString(CultureInfo.InvariantCulture),
                        r.ProviderName,
                        r.Status,
                        r.UsesCount.ToString(CultureInfo.InvariantCulture),
                        r.UniqueCustomersCount.ToString(CultureInfo.InvariantCulture),
                        r.DiscountValueGiven.ToString(CultureInfo.InvariantCulture),
                        r.BillAmountTotal.ToString(CultureInfo.InvariantCulture)
                        }));
                    fileName = $"admin_uses_by_provider_{stamp}.csv";
                    break;
                }
            case "uses-by-book":
            case "books":
                {
                    var res = await GetUsesByBookReportAsync(period, fromUtc, toUtc, ct);
                    if (!res.Succeeded || res.Value is null)
                        return ServiceResult<CsvExportFileDto>.Fail(res.ErrorCode ?? "report_error");

                    csvBody = BuildCsv(
                        ["BookId", "BookTitle", "BooksSoldCount", "UsesCount", "DiscountValueGiven", "RevenueTotal"],
                        res.Value.Select(r => new[]
                        {
                        r.BookId.ToString(CultureInfo.InvariantCulture),
                        r.BookTitle,
                        r.BooksSoldCount.ToString(CultureInfo.InvariantCulture),
                        r.UsesCount.ToString(CultureInfo.InvariantCulture),
                        r.DiscountValueGiven.ToString(CultureInfo.InvariantCulture),
                        r.RevenueTotal.ToString(CultureInfo.InvariantCulture)
                        }));
                    fileName = $"admin_uses_by_book_{stamp}.csv";
                    break;
                }
            case "customers":
                {
                    var res = await GetCustomersReportAsync(period ?? "all", fromUtc, toUtc, ct);
                    if (!res.Succeeded || res.Value is null)
                        return ServiceResult<CsvExportFileDto>.Fail(res.ErrorCode ?? "report_error");

                    csvBody = BuildCsv(
                        ["UserId", "FullName", "PhoneNumber", "Status", "CreatedAtUtc", "TotalSavings", "PurchasedBooksCount", "RedemptionsCount"],
                        res.Value.Select(r => new[]
                        {
                        r.UserId.ToString(CultureInfo.InvariantCulture),
                        r.FullName,
                        r.PhoneNumber,
                        r.Status,
                        r.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture),
                        r.TotalSavings.ToString(CultureInfo.InvariantCulture),
                        r.PurchasedBooksCount.ToString(CultureInfo.InvariantCulture),
                        r.RedemptionsCount.ToString(CultureInfo.InvariantCulture)
                        }));
                    fileName = $"admin_customers_report_{stamp}.csv";
                    break;
                }
            case "reconciliation":
            case "daily-reconciliation":
                {
                    var res = await GetDailyReconciliationAsync(fromUtc, ct);
                    if (!res.Succeeded || res.Value is null)
                        return ServiceResult<CsvExportFileDto>.Fail(res.ErrorCode ?? "report_error");

                    csvBody = BuildCsv(
                        ["PaymentId", "OrderId", "GatewayReference", "PaymentCreatedAtUtc", "PaidAtUtc", "PaymentAmount", "OrderAmount", "PaymentStatus", "OrderStatus", "ReconciliationStatus"],
                        res.Value.Select(r => new[]
                        {
                        r.PaymentId.ToString(CultureInfo.InvariantCulture),
                        r.OrderId.ToString(CultureInfo.InvariantCulture),
                        r.GatewayReference ?? string.Empty,
                        r.PaymentCreatedAtUtc.ToString("O", CultureInfo.InvariantCulture),
                        r.PaidAtUtc?.ToString("O", CultureInfo.InvariantCulture) ?? string.Empty,
                        r.PaymentAmount.ToString(CultureInfo.InvariantCulture),
                        r.OrderAmount.ToString(CultureInfo.InvariantCulture),
                        r.PaymentStatus,
                        r.OrderStatus,
                        r.ReconciliationStatus
                        }));
                    fileName = $"admin_daily_reconciliation_{stamp}.csv";
                    break;
                }
            default:
                return ServiceResult<CsvExportFileDto>.Fail("unsupported_report_type");
        }

        // UTF-8 BOM لضمان فتح النصوص العربية في Excel بدون مشاكل ترميز
        var utf8Bom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        var bytes = utf8Bom.GetBytes(csvBody);

        return ServiceResult<CsvExportFileDto>.Ok(
            new CsvExportFileDto(fileName, "text/csv; charset=utf-8", bytes));
    }

    private static string BuildCsv(string[] headers, IEnumerable<string[]> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", headers.Select(EscapeCsv)));
        foreach (var row in rows)
            sb.AppendLine(string.Join(",", row.Select(EscapeCsv)));
        return sb.ToString();
    }

    private static string EscapeCsv(string? value)
    {
        var v = value ?? string.Empty;
        if (v.Contains('"'))
            v = v.Replace("\"", "\"\"");
        if (v.Contains(',') || v.Contains('"') || v.Contains('\n') || v.Contains('\r'))
            return $"\"{v}\"";
        return v;
    }

    private static (DateTime StartUtc, DateTime EndUtc) ResolveDateRange(
        string? period, DateTime? fromUtc, DateTime? toUtc, DateTime nowUtc)
    {
        var key = (period ?? "month").Trim().ToLowerInvariant();
        if (key == "custom" && fromUtc.HasValue && toUtc.HasValue)
        {
            var start = fromUtc.Value <= toUtc.Value ? fromUtc.Value : toUtc.Value;
            var end = fromUtc.Value <= toUtc.Value ? toUtc.Value : fromUtc.Value;
            return (start, end);
        }

        return key switch
        {
            "today" => (nowUtc.Date, nowUtc),
            "week" => (nowUtc.Date.AddDays(-6), nowUtc),
            "all" => (DateTime.MinValue.ToUniversalTime(), nowUtc),
            _ => (nowUtc.Date.AddDays(-29), nowUtc)
        };
    }
}