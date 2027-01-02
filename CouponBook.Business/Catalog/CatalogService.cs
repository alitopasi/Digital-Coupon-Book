using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Business.Catalog;

public interface ICatalogService
{
    Task<List<CityDto>> GetCitiesAsync();
    Task<List<CategoryDto>> GetCategoriesAsync();
    Task<List<BookListItemDto>> GetBooksAsync(int? cityId, int? categoryId, string? search = null);
    Task<BookDetailDto?> GetBookAsync(int id);
    Task<ProviderDetailsDto?> GetProviderDetailsAsync(
    int providerId,
    CancellationToken cancellationToken = default);
}

public class CatalogService : ICatalogService
{
    private readonly AppDbContext _db;

    public CatalogService(AppDbContext db) => _db = db;

    private IQueryable<Book> Visible(DateTime now) =>
    _db.Books
        .AsNoTracking()
        .Where(b =>
            (b.Status == BookStatus.Published ||
             b.Status == BookStatus.SoldOut) &&
            b.SaleStartAt <= now &&
            b.SaleEndAt >= now);

    public Task<List<CityDto>> GetCitiesAsync() =>
        _db.Cities
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.NameEn)
            .Select(x => new CityDto(x.Id, x.NameAr, x.NameEn))
            .ToListAsync();

    public Task<List<CategoryDto>> GetCategoriesAsync() =>
        _db.Categories
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.NameEn)
            .Select(x => new CategoryDto(x.Id,x.NameAr,x.NameEn,x.Icon,x.IconImageUrl))
            .ToListAsync();

    private IQueryable<Book> Filter(DateTime now, int? cityId, int? categoryId, string? search)
    {
        var q = Visible(now);

        if (cityId.HasValue)
            q = q.Where(x => x.CityId == cityId.Value);

        if (categoryId.HasValue)
            q = q.Where(x => x.Vouchers.Any(v => v.Provider.CategoryId == categoryId.Value));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(x => x.Title.Contains(term) ||
                             x.Vouchers.Any(v => v.Title.Contains(term) ||
                                                 v.Provider.Name.Contains(term)));
        }

        return q;
    }

    private static int CalculateCopiesLeft(IEnumerable<int> quotas, int sold)
    {
        var quotaList = quotas.ToList();
        if (quotaList.Count == 0)
            return 0;

        return quotaList.Min(q => Math.Max(0, q - sold));
    }

    public async Task<List<BookListItemDto>> GetBooksAsync(int? cityId, int? categoryId, string? search = null)
    {
        var now = DateTime.UtcNow;

        var books = await Filter(now, cityId, categoryId, search)
            .Include(x => x.City)
            .Include(x => x.Vouchers)
            .Select(b => new
            {
                b.Id,
                b.Title,
                b.CoverUrl,
                b.City,
                b.Status,
                b.Price,
                b.Currency,
                b.ValidityDays,
                b.SaleEndAt,
                VoucherCount = b.Vouchers.Count,
                Total = b.Vouchers.Sum(v => v.FaceValue * v.UsageLimit),
                Quotas = b.Vouchers.Select(v => v.ProviderQuota).ToList()
            })
            .ToListAsync();

        if (books.Count == 0)
            return new List<BookListItemDto>();

        var bookIds = books.Select(b => b.Id).ToList();

        var soldByBookId = await _db.PurchasedBooks
            .AsNoTracking()
            .Where(pb => bookIds.Contains(pb.BookId) &&
                         pb.Status != PurchasedBookStatus.Refunded)
            .GroupBy(pb => pb.BookId)
            .Select(g => new { BookId = g.Key, Sold = g.Count() })
            .ToDictionaryAsync(x => x.BookId, x => x.Sold);

        return books.Select(b =>
        {
            var sold = soldByBookId.GetValueOrDefault(b.Id, 0);
            var copiesLeft = CalculateCopiesLeft(b.Quotas, sold);

            return new BookListItemDto(
                b.Id,
                b.Title,
                b.CoverUrl,
                new CityDto(b.City.Id, b.City.NameAr, b.City.NameEn),
                b.Price,
                b.Currency,
                b.ValidityDays,
                b.SaleEndAt,
                b.VoucherCount,
                b.Total,
                copiesLeft,
                b.Status);
        }).ToList();
    }

    public async Task<BookDetailDto?> GetBookAsync(int id)
    {
        var now = DateTime.UtcNow;

        var b = await Visible(now)
            .Include(x => x.City)
            .Include(x => x.Vouchers)
                .ThenInclude(v => v.Provider)
                    .ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (b is null)
            return null;

        var sold = await _db.PurchasedBooks
            .AsNoTracking()
            .CountAsync(x => x.BookId == id && x.Status != PurchasedBookStatus.Refunded);

        var left = CalculateCopiesLeft(b.Vouchers.Select(v => v.ProviderQuota), sold);

        return new BookDetailDto(
            b.Id,
            b.Title,
            b.Description,
            b.CoverUrl,
            new CityDto(b.City.Id, b.City.NameAr, b.City.NameEn),
            b.Price,
            b.Currency,
            b.ValidityDays,
            b.SaleStartAt,
            b.SaleEndAt,
            b.Vouchers.Sum(v => v.FaceValue * v.UsageLimit),
            left,
           b.Vouchers
    .OrderBy(v => v.DisplayOrder)
    .ThenBy(v => v.Id)
    .Select(v => new VoucherDto(
        v.Id,
        v.Title,
        v.Description,
        v.DiscountType,
        v.DiscountValue,
        v.FaceValue,
        v.UsageLimit,
        v.Terms,

        new ProviderDto(
            v.Provider.Id,
            v.Provider.Name,
            v.Provider.LogoUrl,

            new CategoryDto(
    v.Provider.Category.Id,
    v.Provider.Category.NameAr,
    v.Provider.Category.NameEn,
    v.Provider.Category.Icon,
    v.Provider.Category.IconImageUrl
)
        ),

        // Voucher Images

        string.IsNullOrWhiteSpace(v.LogoUrl)
            ? v.Provider.LogoUrl
            : v.LogoUrl,

        v.BackgroundUrl,

        v.OfferImageUrl))
                         
         .ToList(),

         b.Status);
    }

    // ==============================
    // Get Provider Details
    // ==============================

    public async Task<ProviderDetailsDto?>
        GetProviderDetailsAsync(
            int providerId,
            CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        // Get active provider

        var provider = await _db.Providers
            .AsNoTracking()
            .Where(p =>
                p.Id == providerId &&
                p.Status == AccountStatus.Active &&
                p.Category.IsActive)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.LogoUrl,
                p.Phone,
                p.WorkingHours,
                p.Address,
                p.MapLink,

                Category = new CategoryDto(
                    p.Category.Id,
                    p.Category.NameAr,
                    p.Category.NameEn,
                    p.Category.Icon,
                    p.Category.IconImageUrl
                )
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (provider == null)
        {
            return null;
        }

        // ==============================
        // Get Provider Offers
        // ==============================

        var offers = await _db.Vouchers
            .AsNoTracking()
            .Where(v =>
                v.ProviderId == providerId &&
                v.Book.Status == BookStatus.Published &&
                v.Book.SaleStartAt <= now &&
                v.Book.SaleEndAt >= now)
            .OrderBy(v => v.BookId)
            .ThenBy(v => v.DisplayOrder)
            .ThenBy(v => v.Id)
            .Select(v => new ProviderOfferDto(
                v.Id,
                v.BookId,
                v.Book.Title,
                v.Title,
                v.Description,
                v.DiscountType,
                v.DiscountValue,
                v.FaceValue,
                v.UsageLimit,
                v.Terms,
                v.LogoUrl ?? v.Provider.LogoUrl,
                v.BackgroundUrl,
                v.OfferImageUrl
            ))
            .ToListAsync(cancellationToken);

        // ==============================
        // Return Provider Details
        // ==============================

        return new ProviderDetailsDto(
            provider.Id,
            provider.Name,
            provider.LogoUrl,
            provider.Phone,
            provider.WorkingHours,
            provider.Address,
            provider.MapLink,
            provider.Category,
            offers.Count,
            offers
        );
    }
}