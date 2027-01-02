using System.ComponentModel.DataAnnotations;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

[ApiController]
[Route("api/admin/quotas")]
[Authorize(Policy = "ActiveAdmin")]
public class AdminQuotasController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminQuotasController(AppDbContext db)
    {
        _db = db;
    }

    // ==============================
    // Get Provider Quotas
    // ==============================

    [HttpGet]
    public async Task<IActionResult> GetProviderQuotas(
        [FromQuery, Range(1, int.MaxValue)] int? bookId = null,
        [FromQuery, Range(1, int.MaxValue)] int? providerId = null,
        [FromQuery, StringLength(150)] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Vouchers
            .AsNoTracking()
            .AsQueryable();

        // Filter by book

        if (bookId.HasValue)
        {
            query = query.Where(voucher =>
                voucher.BookId == bookId.Value);
        }

        // Filter by provider

        if (providerId.HasValue)
        {
            query = query.Where(voucher =>
                voucher.ProviderId == providerId.Value);
        }

        // Search by provider or book name

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchText = search
                .Trim()
                .ToLowerInvariant();

            query = query.Where(voucher =>
                voucher.Provider.Name
                    .ToLower()
                    .Contains(searchText) ||

                voucher.Book.Title
                    .ToLower()
                    .Contains(searchText));
        }

        // ==============================
        // Get Voucher Quotas
        // ==============================

        var vouchers = await query
            .Select(voucher => new
            {
                voucher.Id,

                voucher.BookId,

                BookTitle = voucher.Book.Title,

                BookStatus = voucher.Book.Status,

                voucher.ProviderId,

                ProviderName = voucher.Provider.Name,

                ProviderLogo = voucher.Provider.LogoUrl,

                ProviderStatus = voucher.Provider.Status,

                CategoryNameAr =
                    voucher.Provider.Category.NameAr,

                CategoryNameEn =
                    voucher.Provider.Category.NameEn,

                voucher.ProviderQuota
            })
            .ToListAsync(cancellationToken);

        // Get distinct book IDs

        var bookIds = vouchers
            .Select(voucher => voucher.BookId)
            .Distinct()
            .ToList();

        // ==============================
        // Calculate Sold Copies
        // ==============================

        var soldByBook = await _db.PurchasedBooks
            .AsNoTracking()
            .Where(book =>
                bookIds.Contains(book.BookId) &&
                book.Status != PurchasedBookStatus.Refunded)
            .GroupBy(book => book.BookId)
            .Select(group => new
            {
                BookId = group.Key,

                Sold = group.Count()
            })
            .ToDictionaryAsync(
                item => item.BookId,
                item => item.Sold,
                cancellationToken);

        // ==============================
        // Calculate Provider Quotas
        // ==============================

        var items = vouchers
            .GroupBy(voucher => new
            {
                voucher.BookId,

                voucher.BookTitle,

                voucher.BookStatus,

                voucher.ProviderId,

                voucher.ProviderName,

                voucher.ProviderLogo,

                voucher.ProviderStatus,

                voucher.CategoryNameAr,

                voucher.CategoryNameEn
            })
            .Select(group =>
            {
                // Lowest quota for the same provider
                // within the same book

                var quota = group.Min(v =>
                    v.ProviderQuota);

                var sold = soldByBook
                    .GetValueOrDefault(group.Key.BookId, 0);

                var remaining = Math.Max(
                    0,
                    quota - sold);

                var percentage = quota > 0
                    ? Math.Min(
                        100m,
                        sold * 100m / quota)
                    : 100m;

                // Determine quota alert

                var alertLevel = percentage >= 100m
                    ? "SoldOut"
                    : percentage >= 80m
                        ? "Warning"
                        : "Normal";

                return new
                {
                    group.Key.BookId,

                    group.Key.BookTitle,

                    BookStatus =
                        group.Key.BookStatus.ToString(),

                    group.Key.ProviderId,

                    group.Key.ProviderName,

                    group.Key.ProviderLogo,

                    ProviderStatus =
                        group.Key.ProviderStatus.ToString(),

                    group.Key.CategoryNameAr,

                    group.Key.CategoryNameEn,

                    VoucherCount = group.Count(),

                    Quota = quota,

                    Sold = sold,

                    Remaining = remaining,

                    UsagePercentage =
                        Math.Round(percentage, 2),

                    AlertLevel = alertLevel,

                    IsWarning =
                        percentage >= 80m &&
                        percentage < 100m,

                    IsSoldOut =
                        remaining == 0
                };
            })
            .OrderByDescending(item =>
                item.UsagePercentage)
            .ThenBy(item => item.ProviderName)
            .ToList();

        // ==============================
        // Return Quota Summary
        // ==============================

        return Ok(new
        {
            TotalProviders = items
                .Select(item => item.ProviderId)
                .Distinct()
                .Count(),

            TotalBooks = items
                .Select(item => item.BookId)
                .Distinct()
                .Count(),

            TotalQuotas = items.Count,

            NormalCount = items.Count(item =>
                item.AlertLevel == "Normal"),

            WarningCount = items.Count(item =>
                item.IsWarning),

            SoldOutCount = items.Count(item =>
                item.IsSoldOut),

            Items = items
        });
    }
    // ==============================
    // Get Book Inventory
    // ==============================

    [HttpGet("books")]
    public async Task<IActionResult> GetBookInventory(
        [FromQuery, Range(1, int.MaxValue)] int? bookId = null,
        [FromQuery, StringLength(150)] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Books
            .AsNoTracking()
            .AsQueryable();

        // Filter by book

        if (bookId.HasValue)
        {
            query = query.Where(book =>
                book.Id == bookId.Value);
        }

        // Search by book title

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchText = search
                .Trim()
                .ToLowerInvariant();

            query = query.Where(book =>
                book.Title.ToLower().Contains(searchText));
        }

        // ==============================
        // Get Books and Providers
        // ==============================

        var books = await query
            .OrderBy(book => book.Title)
            .Select(book => new
            {
                book.Id,

                book.Title,

                book.CoverUrl,

                book.Status,

                book.Price,

                book.Currency,

                book.SaleStartAt,

                book.SaleEndAt,

                CityNameAr = book.City.NameAr,

                CityNameEn = book.City.NameEn,

                Vouchers = book.Vouchers
                    .Select(voucher => new
                    {
                        voucher.ProviderId,

                        ProviderName =
                            voucher.Provider.Name,

                        voucher.ProviderQuota
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        // Get book IDs

        var bookIds = books
            .Select(book => book.Id)
            .ToList();

        // ==============================
        // Calculate Sold Copies
        // ==============================

        var soldByBook = await _db.PurchasedBooks
            .AsNoTracking()
            .Where(purchasedBook =>
                bookIds.Contains(purchasedBook.BookId) &&
                purchasedBook.Status !=
                    PurchasedBookStatus.Refunded)
            .GroupBy(purchasedBook =>
                purchasedBook.BookId)
            .Select(group => new
            {
                BookId = group.Key,

                Sold = group.Count()
            })
            .ToDictionaryAsync(
                item => item.BookId,
                item => item.Sold,
                cancellationToken);

        // ==============================
        // Calculate Book Inventory
        // ==============================

        var items = books.Select(book =>
        {
            var sold = soldByBook
                .GetValueOrDefault(book.Id, 0);

            // Group vouchers by provider

            var providers = book.Vouchers
                .GroupBy(voucher => new
                {
                    voucher.ProviderId,
                    voucher.ProviderName
                })
                .Select(group =>
                {
                    var quota = group.Min(v =>
                        v.ProviderQuota);

                    return new
                    {
                        group.Key.ProviderId,

                        group.Key.ProviderName,

                        Quota = quota,

                        Sold = sold,

                        Remaining = Math.Max(
                            0,
                            quota - sold)
                    };
                })
                .OrderBy(provider => provider.ProviderName)
                .ToList();

            // Calculate minimum quota

            var minimumQuota = providers.Count == 0
                ? 0
                : providers.Min(provider =>
                    provider.Quota);

            // Calculate available copies

            var copiesLeft = Math.Max(
                0,
                minimumQuota - sold);

            // Calculate usage percentage

            var usagePercentage = minimumQuota > 0
                ? Math.Min(
                    100m,
                    sold * 100m / minimumQuota)
                : 0m;

            // Check inventory status

            var hasVouchers = book.Vouchers.Count > 0;

            var isSoldOut =
                hasVouchers && copiesLeft == 0;

            var inventoryStatus = !hasVouchers
                ? "NoVouchers"
                : isSoldOut
                    ? "SoldOut"
                    : usagePercentage >= 80m
                        ? "Warning"
                        : "Available";

            return new
            {
                BookId = book.Id,

                BookTitle = book.Title,

                book.CoverUrl,

                book.CityNameAr,

                book.CityNameEn,

                book.Price,

                book.Currency,

                book.SaleStartAt,

                book.SaleEndAt,

                BookStatus = book.Status.ToString(),

                VoucherCount = book.Vouchers.Count,

                ProvidersCount = providers.Count,

                Providers = providers,

                MinimumQuota = minimumQuota,

                SoldCopies = sold,

                CopiesLeft = copiesLeft,

                UsagePercentage =
                    Math.Round(usagePercentage, 2),

                InventoryStatus = inventoryStatus,

                IsSoldOut = isSoldOut,

                HasVouchers = hasVouchers
            };
        }).ToList();

        // ==============================
        // Return Inventory Summary
        // ==============================

        return Ok(new
        {
            TotalBooks = items.Count,

            AvailableBooks = items.Count(item =>
                item.CopiesLeft > 0),

            SoldOutBooks = items.Count(item =>
                item.IsSoldOut),

            WarningBooks = items.Count(item =>
                item.InventoryStatus == "Warning"),

            BooksWithoutVouchers = items.Count(item =>
                !item.HasVouchers),

            Items = items
        });
    }
}