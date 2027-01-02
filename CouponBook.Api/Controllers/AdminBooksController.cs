using System.ComponentModel.DataAnnotations;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

public record CreateBookRequest(
    [Range(1, int.MaxValue)]
    int CityId,

    [Required, StringLength(150)]
    string Title,

    [Required, StringLength(2000)]
    string Description,

    decimal Price,

    [Range(1, int.MaxValue)]
    int ValidityDays,

    DateTimeOffset SaleStartAt,

    DateTimeOffset SaleEndAt,

    [StringLength(500)]
    string? CoverUrl = null
);

public record CreateBookVoucherRequest(
    [Range(1, int.MaxValue)]
    int ProviderId,

    [Required, StringLength(150)]
    string Title,

    [Required, StringLength(2000)]
    string Description,

    DiscountType DiscountType,

    decimal? DiscountValue,

    decimal FaceValue,

    [Range(1, int.MaxValue)]
    int UsageLimit,

    [Range(1, int.MaxValue)]
    int ProviderQuota,

    [Required, StringLength(2000)]
    string Terms,

    [Range(0, int.MaxValue)]
    int DisplayOrder,

    // Voucher Images

    [StringLength(500)]
    string? LogoUrl = null,

    [StringLength(500)]
    string? BackgroundUrl = null,

    [StringLength(500)]
    string? OfferImageUrl = null
);

public record UpdateBookRequest(
    [Range(1, int.MaxValue)] int CityId,

    [Required, StringLength(150)]
    string Title,

    [Required, StringLength(2000)]
    string Description,

    [StringLength(500)]
    string? CoverUrl,

    decimal Price,

    [Range(1, int.MaxValue)]
    int ValidityDays,

    DateTimeOffset SaleStartAt,

    DateTimeOffset SaleEndAt);

[ApiController]
[Route("api/admin/books")]
[Authorize(Policy = "ActiveAdmin")]
public class AdminBooksController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminBooksController(AppDbContext db)
    {
        _db = db;
    }

    // ==============================
    // Get All Admin Books
    // ==============================

    [HttpGet]
    public async Task<IActionResult> GetBooks(
        [FromQuery, StringLength(150)] string? search = null,
        [FromQuery] BookStatus? status = null,
        [FromQuery, Range(1, int.MaxValue)] int? cityId = null,
        [FromQuery, Range(1, 10000000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Books
            .AsNoTracking()
            .AsQueryable();

        // Search by book title

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchText = search.Trim().ToLowerInvariant();

            query = query.Where(book =>
                book.Title.ToLower().Contains(searchText));
        }

        // Filter by book status

        if (status.HasValue)
        {
            if (!Enum.IsDefined(status.Value))
            {
                return BadRequest(new
                {
                    code = "invalid_book_status"
                });
            }

            query = query.Where(book =>
                book.Status == status.Value);
        }

        // Filter by city

        if (cityId.HasValue)
        {
            query = query.Where(book =>
                book.CityId == cityId.Value);
        }

        // Count matching books

        var total = await query
            .CountAsync(cancellationToken);

        // Get books

        var books = await query
            .OrderByDescending(book => book.CreatedAt)
            .ThenByDescending(book => book.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(book => new
            {
                book.Id,
                book.Title,
                book.Description,
                book.CoverUrl,

                book.CityId,

                CityNameAr = book.City.NameAr,
                CityNameEn = book.City.NameEn,

                book.Price,
                book.Currency,
                book.ValidityDays,

                book.SaleStartAt,
                book.SaleEndAt,

                book.Status,
                book.CreatedAt,

                VoucherCount = book.Vouchers.Count(),

                TotalFaceValue = book.Vouchers
                    .Sum(voucher =>
                        (decimal?)(voucher.FaceValue *
                        voucher.UsageLimit)) ?? 0m,

                MinimumQuota = book.Vouchers
                    .Min(voucher =>
                        (int?)voucher.ProviderQuota) ?? 0,

                SoldCopies = _db.PurchasedBooks.Count(
                    purchasedBook =>
                        purchasedBook.BookId == book.Id &&
                        purchasedBook.Status !=
                            PurchasedBookStatus.Refunded)
            })
            .ToListAsync(cancellationToken);

        // Format response

        var items = books.Select(book =>
        {
            var copiesLeft = Math.Max(
                0,
                book.MinimumQuota - book.SoldCopies);

            return new
            {
                book.Id,

                Name = book.Title,

                book.Description,
                book.CoverUrl,

                book.CityId,
                book.CityNameAr,
                book.CityNameEn,

                book.Price,
                book.Currency,
                book.ValidityDays,

                book.SaleStartAt,
                book.SaleEndAt,

                Status = book.Status.ToString(),

                book.VoucherCount,
                book.TotalFaceValue,

                book.MinimumQuota,
                book.SoldCopies,

                CopiesLeft = copiesLeft,

                IsSoldOut =
                    book.VoucherCount > 0 &&
                    copiesLeft == 0,

                book.CreatedAt
            };
        });

        return Ok(new
        {
            total,
            page,
            pageSize,

            totalPages = (int)Math.Ceiling(
                (double)total / pageSize),

            items
        });
    }

    // ==============================
    // Get Admin Book Details
    // ==============================

    [HttpGet("{id:int:min(1)}")]
    public async Task<IActionResult> GetBookDetails(
        int id,
        CancellationToken cancellationToken)
    {
        // Get book information

        var book = await _db.Books
            .AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new
            {
                b.Id,
                b.Title,
                b.Description,
                b.CoverUrl,

                b.CityId,

                CityNameAr = b.City.NameAr,
                CityNameEn = b.City.NameEn,

                b.Price,
                b.Currency,
                b.ValidityDays,

                b.SaleStartAt,
                b.SaleEndAt,

                b.Status,
                b.CreatedAt
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (book == null)
        {
            return NotFound(new
            {
                code = "book_not_found"
            });
        }

        // ==============================
        // Get Book Vouchers
        // ==============================

        var vouchers = await _db.Vouchers
            .AsNoTracking()
            .Where(voucher => voucher.BookId == id)
            .OrderBy(voucher => voucher.DisplayOrder)
            .ThenBy(voucher => voucher.Id)
            .Select(voucher => new
            {
                voucher.Id,
                voucher.BookId,

                voucher.Title,
                voucher.Description,

                voucher.DiscountType,
                voucher.DiscountValue,

                voucher.FaceValue,
                voucher.UsageLimit,
                voucher.ProviderQuota,

                voucher.Terms,
                voucher.DisplayOrder,

                // Voucher Images

                LogoUrl = voucher.LogoUrl ?? voucher.Provider.LogoUrl,

                voucher.BackgroundUrl,

                voucher.OfferImageUrl,

                Provider = new
                {
                    Id = voucher.ProviderId,

                    Name = voucher.Provider.Name,

                    LogoUrl = voucher.Provider.LogoUrl,

                    CategoryId = voucher.Provider.CategoryId,

                    Status = voucher.Provider.Status
                }
            })
            .ToListAsync(cancellationToken);

        // ==============================
        // Calculate Sold Copies
        // ==============================

        var soldCopies = await _db.PurchasedBooks
            .AsNoTracking()
            .CountAsync(purchasedBook =>
                purchasedBook.BookId == id &&
                purchasedBook.Status !=
                    PurchasedBookStatus.Refunded,
                cancellationToken);

        // ==============================
        // Calculate Total Face Value
        // ==============================

        var totalFaceValue = vouchers.Sum(voucher =>
            voucher.FaceValue * voucher.UsageLimit);

        // ==============================
        // Calculate Minimum Quota
        // ==============================

        var minimumQuota = vouchers.Count == 0
            ? 0
            : vouchers.Min(voucher =>
                voucher.ProviderQuota);

        var copiesLeft = Math.Max(
            0,
            minimumQuota - soldCopies);

        // ==============================
        // Calculate Providers Count
        // ==============================

        var providersCount = vouchers
            .Select(voucher => voucher.Provider.Id)
            .Distinct()
            .Count();

        // ==============================
        // Return Book Details
        // ==============================

        return Ok(new
        {
            book.Id,

            Name = book.Title,

            book.Description,
            book.CoverUrl,

            book.CityId,
            book.CityNameAr,
            book.CityNameEn,

            book.Price,
            book.Currency,
            book.ValidityDays,

            book.SaleStartAt,
            book.SaleEndAt,

            Status = book.Status.ToString(),

            book.CreatedAt,

            VoucherCount = vouchers.Count,

            ProvidersCount = providersCount,

            TotalFaceValue = totalFaceValue,

            MinimumQuota = minimumQuota,

            SoldCopies = soldCopies,

            CopiesLeft = copiesLeft,

            IsSoldOut =
                vouchers.Count > 0 &&
                copiesLeft == 0,

            Vouchers = vouchers
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreateBook(
        CreateBookRequest request,
        CancellationToken cancellationToken)
    {
        

        if (!IsPositiveAmount(request.Price))
        {
            return BadRequest(new { code = "invalid_price" });
        }

        if (request.SaleStartAt == default ||
            request.SaleEndAt <= request.SaleStartAt)
        {
            return BadRequest(new { code = "invalid_sale_dates" });
        }

        var cityExists = await _db.Cities.AnyAsync(
            city => city.Id == request.CityId && city.IsActive,
            cancellationToken);

        if (!cityExists)
        {
            return NotFound(new { code = "active_city_not_found" });
        }

        var book = new Book
        {
            CityId = request.CityId,

            Title = request.Title.Trim(),

            Description = request.Description.Trim(),

            // Book Cover Image

            CoverUrl = string.IsNullOrWhiteSpace(request.CoverUrl)
        ? string.Empty
        : request.CoverUrl.Trim(),

            Price = request.Price,

            Currency = "JOD",

            ValidityDays = request.ValidityDays,

            SaleStartAt = request.SaleStartAt.UtcDateTime,

            SaleEndAt = request.SaleEndAt.UtcDateTime,

            Status = BookStatus.Draft
        };

        _db.Books.Add(book);
        await _db.SaveChangesAsync(cancellationToken);

        return StatusCode(201, new { id = book.Id, status = book.Status });
    }

    // ==============================
    // Update Book
    // ==============================

    [HttpPut("{bookId:int:min(1)}")]
    public async Task<IActionResult> UpdateBook(
        int bookId,
        UpdateBookRequest request,
        CancellationToken cancellationToken)
    {
        // Get authenticated admin ID

        if (!int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out var adminId))
        {
            return Forbid();
        }

        // Validate price

        if (!IsPositiveAmount(request.Price))
        {
            return BadRequest(new
            {
                code = "invalid_price"
            });
        }

        // Validate sale dates

        if (request.SaleStartAt == default ||
            request.SaleEndAt <= request.SaleStartAt)
        {
            return BadRequest(new
            {
                code = "invalid_sale_dates"
            });
        }

        // Validate city

        var cityExists = await _db.Cities
            .AnyAsync(city =>
                city.Id == request.CityId &&
                city.IsActive,
                cancellationToken);

        if (!cityExists)
        {
            return NotFound(new
            {
                code = "active_city_not_found"
            });
        }

        // Start transaction

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        // Lock book

        var book = await LockBookAsync(
            bookId,
            cancellationToken);

        if (book == null)
        {
            return NotFound(new
            {
                code = "book_not_found"
            });
        }

        // Protect published book settings

        if (book.Status != BookStatus.Draft)
        {
            if (book.ValidityDays != request.ValidityDays)
            {
                return Conflict(new
                {
                    code = "cannot_change_published_book_validity"
                });
            }

            if (book.CityId != request.CityId)
            {
                return Conflict(new
                {
                    code = "cannot_change_published_book_city"
                });
            }
        }

        // Store previous values for activity log

        var previousValues = new
        {
            book.Title,
            book.Description,
            book.CoverUrl,
            book.CityId,
            book.Price,
            book.ValidityDays,
            book.SaleStartAt,
            book.SaleEndAt
        };

        // Update book information

        book.Title = request.Title.Trim();

        book.Description = request.Description.Trim();

        if (request.CoverUrl != null)
        {
            book.CoverUrl = request.CoverUrl.Trim();
        }

        book.CityId = request.CityId;

        book.Price = request.Price;

        book.ValidityDays = request.ValidityDays;

        book.SaleStartAt =
            request.SaleStartAt.UtcDateTime;

        book.SaleEndAt =
            request.SaleEndAt.UtcDateTime;

        // Record admin activity

        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = adminId,

            ActorType = ActorType.Admin,

            AdminId = adminId,

            Action = "UPDATE_BOOK",

            EntityType = "Book",

            EntityId = book.Id.ToString(),

            Result = "SUCCESS",

            MetadataJson =
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    Before = previousValues,

                    After = new
                    {
                        book.Title,
                        book.Description,
                        book.CoverUrl,
                        book.CityId,
                        book.Price,
                        book.ValidityDays,
                        book.SaleStartAt,
                        book.SaleEndAt
                    }
                }),

            Ip = HttpContext.Connection
                .RemoteIpAddress?.ToString(),

            CreatedAt = DateTime.UtcNow
        });

        // Save changes

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            message = "Book updated successfully",

            book = new
            {
                book.Id,
                book.Title,
                book.Description,
                book.CoverUrl,
                book.CityId,
                book.Price,
                book.Currency,
                book.ValidityDays,
                book.SaleStartAt,
                book.SaleEndAt,

                Status = book.Status.ToString()
            }
        });
    }

    // ==============================
    // Duplicate Book
    // ==============================

    [HttpPost("{bookId:int:min(1)}/duplicate")]
    public async Task<IActionResult> DuplicateBook(
        int bookId,
        CancellationToken cancellationToken)
    {
        // Get authenticated admin ID

        if (!int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out var adminId))
        {
            return Forbid();
        }

        // Start transaction

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        // Lock original book

        var originalBook = await LockBookAsync(
            bookId,
            cancellationToken);

        if (originalBook == null)
        {
            return NotFound(new
            {
                code = "book_not_found"
            });
        }

        // Get original vouchers

        var originalVouchers = await _db.Vouchers
            .AsNoTracking()
            .Where(voucher =>
                voucher.BookId == originalBook.Id)
            .OrderBy(voucher => voucher.DisplayOrder)
            .ThenBy(voucher => voucher.Id)
            .ToListAsync(cancellationToken);

        // Generate duplicate title

        const string suffix = " - نسخة";

        var originalTitle = originalBook.Title.Trim();

        var maxTitleLength = 150 - suffix.Length;

        if (originalTitle.Length > maxTitleLength)
        {
            originalTitle = originalTitle
                .Substring(0, maxTitleLength);

            if (char.IsHighSurrogate(originalTitle[^1]))
            {
                originalTitle = originalTitle[..^1];
            }
        }

        var newTitle = originalTitle + suffix;

        // Create new draft book

        var newBook = new Book
        {
            Title = newTitle,

            Description = originalBook.Description,

            CoverUrl = originalBook.CoverUrl,

            CityId = originalBook.CityId,

            Price = originalBook.Price,

            Currency = originalBook.Currency,

            ValidityDays = originalBook.ValidityDays,

            SaleStartAt = originalBook.SaleStartAt,

            SaleEndAt = originalBook.SaleEndAt,

            TotalFaceValue = originalVouchers.Sum(v =>
                v.FaceValue * v.UsageLimit),

            Status = BookStatus.Draft,

            CreatedAt = DateTime.UtcNow
        };

        _db.Books.Add(newBook);

        await _db.SaveChangesAsync(cancellationToken);

        // ==============================
        // Duplicate Vouchers
        // ==============================

        foreach (var voucher in originalVouchers)
        {
            var newVoucher = new Voucher
            {
                BookId = newBook.Id,

                ProviderId = voucher.ProviderId,

                Title = voucher.Title,

                Description = voucher.Description,

                DiscountType = voucher.DiscountType,

                DiscountValue = voucher.DiscountValue,

                FaceValue = voucher.FaceValue,

                UsageLimit = voucher.UsageLimit,

                ProviderQuota = voucher.ProviderQuota,

                Terms = voucher.Terms,

                DisplayOrder = voucher.DisplayOrder,

                // Copy Voucher Images

                LogoUrl = voucher.LogoUrl,

                BackgroundUrl = voucher.BackgroundUrl,

                OfferImageUrl = voucher.OfferImageUrl
            };

            _db.Vouchers.Add(newVoucher);
        }

        // ==============================
        // Record Admin Activity
        // ==============================

        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = adminId,

            ActorType = ActorType.Admin,

            AdminId = adminId,

            Action = "DUPLICATE_BOOK",

            EntityType = "Book",

            EntityId = newBook.Id.ToString(),

            Result = "SUCCESS",

            MetadataJson =
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    originalBookId = originalBook.Id,

                    originalBookTitle = originalBook.Title,

                    newBookId = newBook.Id,

                    newBookTitle = newBook.Title,

                    copiedVouchers = originalVouchers.Count
                }),

            Ip = HttpContext.Connection
                .RemoteIpAddress?.ToString(),

            CreatedAt = DateTime.UtcNow
        });

        // Save changes

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return StatusCode(201, new
        {
            message = "Book duplicated successfully",

            originalBookId = originalBook.Id,

            newBook = new
            {
                newBook.Id,

                newBook.Title,

                newBook.Price,

                newBook.Currency,

                newBook.CityId,

                newBook.ValidityDays,

                Status = newBook.Status.ToString(),

                VoucherCount = originalVouchers.Count,

                SoldCopies = 0,

                newBook.CreatedAt
            }
        });
    }

    // ==============================
    // Delete Book
    // ==============================

    [HttpDelete("{bookId:int:min(1)}")]
    public async Task<IActionResult> DeleteBook(
        int bookId,
        CancellationToken cancellationToken)
    {
        // Get authenticated admin ID

        if (!int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out var adminId))
        {
            return Forbid();
        }

        // Start transaction

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        // Lock book

        var book = await LockBookAsync(
            bookId,
            cancellationToken);

        if (book == null)
        {
            return NotFound(new
            {
                code = "book_not_found"
            });
        }

        // Only allow deleting draft books

        if (book.Status != BookStatus.Draft)
        {
            return Conflict(new
            {
                code = "only_draft_books_can_be_deleted"
            });
        }

        // Check existing orders

        var hasOrders = await _db.Orders
            .AnyAsync(order =>
                order.BookId == bookId,
                cancellationToken);

        if (hasOrders)
        {
            return Conflict(new
            {
                code = "book_has_orders"
            });
        }

        // Check purchased books

        var hasPurchases = await _db.PurchasedBooks
            .AnyAsync(purchasedBook =>
                purchasedBook.BookId == bookId,
                cancellationToken);

        if (hasPurchases)
        {
            return Conflict(new
            {
                code = "book_has_purchases"
            });
        }

        // Check promo code associations

        var hasPromoCodes = await _db.PromoCodeBooks
            .AnyAsync(promo =>
                promo.BookId == bookId,
                cancellationToken);

        if (hasPromoCodes)
        {
            return Conflict(new
            {
                code = "book_linked_to_promo_codes"
            });
        }

        // Lock related vouchers

        var vouchers = await _db.Vouchers
            .FromSqlInterpolated(
                $"SELECT * FROM \"Vouchers\" WHERE \"BookId\" = {bookId} ORDER BY \"Id\" FOR UPDATE")
            .AsTracking()
            .ToListAsync(cancellationToken);

        var voucherIds = vouchers
            .Select(voucher => voucher.Id)
            .ToList();

        // Check customer vouchers

        var hasCustomerVouchers = await _db.CustomerVouchers
            .AnyAsync(voucher =>
                voucherIds.Contains(voucher.VoucherId),
                cancellationToken);

        if (hasCustomerVouchers)
        {
            return Conflict(new
            {
                code = "book_has_customer_vouchers"
            });
        }

        // Check WhatsApp message history

        var hasMessages = await _db.WhatsAppMessages
            .AnyAsync(message =>
                message.BookId == bookId ||
                (message.VoucherId.HasValue &&
                 voucherIds.Contains(message.VoucherId.Value)),
                cancellationToken);

        if (hasMessages)
        {
            return Conflict(new
            {
                code = "book_has_message_history"
            });
        }

        // Store information before deletion

        var deletedBookTitle = book.Title;

        var deletedVouchersCount = vouchers.Count;

        // Delete related vouchers

        _db.Vouchers.RemoveRange(vouchers);

        // Delete book

        _db.Books.Remove(book);

        // ==============================
        // Record Admin Activity
        // ==============================

        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = adminId,

            ActorType = ActorType.Admin,

            AdminId = adminId,

            Action = "DELETE_BOOK",

            EntityType = "Book",

            EntityId = bookId.ToString(),

            Result = "SUCCESS",

            MetadataJson =
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    bookId,

                    title = deletedBookTitle,

                    book.CityId,

                    book.Price,

                    book.Currency,

                    book.ValidityDays,

                    deletedVouchersCount,

                    deletedVoucherIds = voucherIds
                }),

            Ip = HttpContext.Connection
                .RemoteIpAddress?.ToString(),

            CreatedAt = DateTime.UtcNow
        });

        // Save changes

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            message = "Book deleted successfully",

            bookId,

            title = deletedBookTitle,

            deletedVouchersCount
        });
    }

    // ==============================
    // Get All Admin Vouchers
    // ==============================

    [HttpGet("vouchers")]
    public async Task<IActionResult> GetVouchers(
        [FromQuery, StringLength(150)] string? search = null,
        [FromQuery, Range(1, int.MaxValue)] int? bookId = null,
        [FromQuery, Range(1, int.MaxValue)] int? providerId = null,
        [FromQuery] DiscountType? discountType = null,
        [FromQuery, Range(1, 10000000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Vouchers
            .AsNoTracking()
            .AsQueryable();

        // ==============================
        // Search
        // ==============================

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchText = search
                .Trim()
                .ToLowerInvariant();

            query = query.Where(voucher =>

                voucher.Title
                    .ToLower()
                    .Contains(searchText) ||

                voucher.Description
                    .ToLower()
                    .Contains(searchText) ||

                voucher.Provider.Name
                    .ToLower()
                    .Contains(searchText) ||

                voucher.Book.Title
                    .ToLower()
                    .Contains(searchText)
            );
        }

        // ==============================
        // Filter by book
        // ==============================

        if (bookId.HasValue)
        {
            query = query.Where(voucher =>
                voucher.BookId == bookId.Value);
        }

        // ==============================
        // Filter by provider
        // ==============================

        if (providerId.HasValue)
        {
            query = query.Where(voucher =>
                voucher.ProviderId == providerId.Value);
        }

        // ==============================
        // Filter by discount type
        // ==============================

        if (discountType.HasValue)
        {
            if (!Enum.IsDefined(discountType.Value))
            {
                return BadRequest(new
                {
                    code = "invalid_discount_type"
                });
            }

            query = query.Where(voucher =>
                voucher.DiscountType == discountType.Value);
        }

        // ==============================
        // Count matching vouchers
        // ==============================

        var total = await query
            .CountAsync(cancellationToken);

        // ==============================
        // Get vouchers with pagination
        // ==============================

        var vouchers = await query
            .OrderBy(voucher => voucher.BookId)
            .ThenBy(voucher => voucher.DisplayOrder)
            .ThenBy(voucher => voucher.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(voucher => new
            {
                voucher.Id,

                voucher.Title,

                voucher.Description,

                // Book information

                voucher.BookId,

                BookTitle = voucher.Book.Title,

                BookStatus = voucher.Book.Status,

                // Provider information

                voucher.ProviderId,

                ProviderName = voucher.Provider.Name,

                ProviderLogo = voucher.Provider.LogoUrl,

                // Voucher Images

                LogoUrl = voucher.LogoUrl ?? voucher.Provider.LogoUrl,

                voucher.BackgroundUrl,

                voucher.OfferImageUrl,

                ProviderStatus = voucher.Provider.Status,

                CategoryId = voucher.Provider.CategoryId,

                // Discount information

                voucher.DiscountType,

                voucher.DiscountValue,

                voucher.FaceValue,

                // Usage information

                voucher.UsageLimit,

                voucher.ProviderQuota,

                voucher.DisplayOrder,

                voucher.Terms,

                TotalFaceValue =
                    voucher.FaceValue * voucher.UsageLimit
            })
            .ToListAsync(cancellationToken);

        // ==============================
        // Format response
        // ==============================

        var items = vouchers.Select(voucher => new
        {
            voucher.Id,

            voucher.Title,

            voucher.Description,

            voucher.BookId,

            voucher.BookTitle,

            BookStatus = voucher.BookStatus.ToString(),

            voucher.ProviderId,

            voucher.ProviderName,

            voucher.ProviderLogo,

            voucher.LogoUrl,

            voucher.BackgroundUrl,

            voucher.OfferImageUrl,

            ProviderStatus = voucher.ProviderStatus.ToString(),

            voucher.CategoryId,

            DiscountType = voucher.DiscountType.ToString(),

            voucher.DiscountValue,

            voucher.FaceValue,

            voucher.TotalFaceValue,

            voucher.UsageLimit,

            voucher.ProviderQuota,

            voucher.DisplayOrder,

            voucher.Terms
        });

        return Ok(new
        {
            total,

            page,

            pageSize,

            totalPages = (int)Math.Ceiling(
                (double)total / pageSize),

            items
        });
    }

    [HttpPost("{bookId:int}/vouchers")]
    public async Task<IActionResult> AddVoucher(
        int bookId,
        CreateBookVoucherRequest request,
        CancellationToken cancellationToken)
    {
       

        if (!IsPositiveAmount(request.FaceValue))
        {
            return BadRequest(new { code = "invalid_face_value" });
        }

        var validDiscount = request.DiscountType switch
        {
            DiscountType.Percentage =>
                request.DiscountValue is decimal percentage &&
                percentage <= 100 &&
                IsPositiveAmount(percentage),

            DiscountType.FixedAmount =>
                request.DiscountValue is decimal amount &&
                IsPositiveAmount(amount),

            DiscountType.FreeItem or DiscountType.BuyOneGetOne =>
                request.DiscountValue is null,

            _ => false
        };

        if (!validDiscount)
        {
            return BadRequest(new { code = "invalid_discount" });
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        var book = await LockBookAsync(bookId, cancellationToken);
        if (book is null)
        {
            return NotFound(new { code = "book_not_found" });
        }

        if (book.Status != BookStatus.Draft)
        {
            return Conflict(new { code = "book_must_be_draft" });
        }

        var providerExists = await _db.Providers.AnyAsync(
            provider => provider.Id == request.ProviderId &&
                        provider.Status == AccountStatus.Active,
            cancellationToken);

        if (!providerExists)
        {
            return NotFound(new { code = "active_provider_not_found" });
        }

        var voucher = new Voucher
        {
            BookId = book.Id,

            ProviderId = request.ProviderId,

            Title = request.Title.Trim(),

            Description = request.Description.Trim(),

            DiscountType = request.DiscountType,

            DiscountValue = request.DiscountValue,

            FaceValue = request.FaceValue,

            UsageLimit = request.UsageLimit,

            ProviderQuota = request.ProviderQuota,

            Terms = request.Terms.Trim(),

            DisplayOrder = request.DisplayOrder,

            // Voucher Images

            LogoUrl = string.IsNullOrWhiteSpace(request.LogoUrl)
         ? null
         : request.LogoUrl.Trim(),

            BackgroundUrl = string.IsNullOrWhiteSpace(request.BackgroundUrl)
         ? null
         : request.BackgroundUrl.Trim(),

            OfferImageUrl = string.IsNullOrWhiteSpace(request.OfferImageUrl)
         ? null
         : request.OfferImageUrl.Trim()
        };

        // Update book total face value

        var totalFaceValue = await CalculateTotalFaceValueAsync(
            book.Id,
            voucher.FaceValue,
            voucher.UsageLimit,
            cancellationToken: cancellationToken);

        if (totalFaceValue > 9_999_999.999m)
        {
            return BadRequest(new
            {
                code = "total_face_value_exceeded"
            });
        }

        book.TotalFaceValue = totalFaceValue;

        _db.Vouchers.Add(voucher);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return StatusCode(201, new { id = voucher.Id, bookId = book.Id });
    }



    // ==============================
    // Update Voucher
    // ==============================

    [HttpPut("{bookId:int:min(1)}/vouchers/{voucherId:int:min(1)}")]
    public async Task<IActionResult> UpdateVoucher(
        int bookId,
        int voucherId,
        CreateBookVoucherRequest request,
        CancellationToken cancellationToken)
    {
        // Get authenticated admin ID

        if (!int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out var adminId))
        {
            return Forbid();
        }

        // Validate face value

        if (!IsPositiveAmount(request.FaceValue))
        {
            return BadRequest(new
            {
                code = "invalid_face_value"
            });
        }

        // Validate discount

        var validDiscount = request.DiscountType switch
        {
            DiscountType.Percentage =>
                request.DiscountValue is decimal percentage &&
                percentage <= 100 &&
                IsPositiveAmount(percentage),

            DiscountType.FixedAmount =>
                request.DiscountValue is decimal amount &&
                IsPositiveAmount(amount),

            DiscountType.FreeItem or
            DiscountType.BuyOneGetOne =>
                request.DiscountValue is null,

            _ => false
        };

        if (!validDiscount)
        {
            return BadRequest(new
            {
                code = "invalid_discount"
            });
        }

        // Start transaction

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        // Lock book

        var book = await LockBookAsync(
            bookId,
            cancellationToken);

        if (book == null)
        {
            return NotFound(new
            {
                code = "book_not_found"
            });
        }

        // Lock voucher

        var vouchers = await _db.Vouchers
            .FromSqlInterpolated(
                $"SELECT * FROM \"Vouchers\" WHERE \"Id\" = {voucherId} AND \"BookId\" = {bookId} FOR UPDATE")
            .AsTracking()
            .ToListAsync(cancellationToken);

        var voucher = vouchers.SingleOrDefault();

        if (voucher == null)
        {
            return NotFound(new
            {
                code = "voucher_not_found"
            });
        }

        // Protect published voucher conditions

        if (book.Status != BookStatus.Draft)
        {
            if (voucher.ProviderId != request.ProviderId ||
                voucher.DiscountType != request.DiscountType ||
                voucher.DiscountValue != request.DiscountValue ||
                voucher.FaceValue != request.FaceValue ||
                voucher.UsageLimit != request.UsageLimit ||
                voucher.ProviderQuota != request.ProviderQuota ||
                voucher.Terms != request.Terms.Trim())
            {
                return Conflict(new
                {
                    code = "cannot_change_published_voucher_conditions"
                });
            }
        }

        // Validate provider

        var providerExists = await _db.Providers
            .AnyAsync(provider =>
                provider.Id == request.ProviderId &&
                provider.Status == AccountStatus.Active,
                cancellationToken);

        if (!providerExists)
        {
            return NotFound(new
            {
                code = "active_provider_not_found"
            });
        }

        // Store previous values

        var previousValues = new
        {
            voucher.Title,
            voucher.Description,
            voucher.ProviderId,
            voucher.DiscountType,
            voucher.DiscountValue,
            voucher.FaceValue,
            voucher.UsageLimit,
            voucher.ProviderQuota,
            voucher.Terms,
            voucher.DisplayOrder,
            voucher.LogoUrl,
            voucher.BackgroundUrl,
            voucher.OfferImageUrl
        };



        // ==============================
        // Update Voucher Information
        // ==============================

        voucher.Title = request.Title.Trim();

        voucher.Description = request.Description.Trim();

        voucher.ProviderId = request.ProviderId;

        voucher.DiscountType = request.DiscountType;

        voucher.DiscountValue = request.DiscountValue;

        voucher.FaceValue = request.FaceValue;

        voucher.UsageLimit = request.UsageLimit;

        voucher.ProviderQuota = request.ProviderQuota;

        voucher.Terms = request.Terms.Trim();

        voucher.DisplayOrder = request.DisplayOrder;

        // ==============================
        // Update Voucher Images
        // ==============================

        if (request.LogoUrl != null)
        {
            voucher.LogoUrl =
                string.IsNullOrWhiteSpace(request.LogoUrl)
                    ? null
                    : request.LogoUrl.Trim();
        }

        if (request.BackgroundUrl != null)
        {
            voucher.BackgroundUrl =
                string.IsNullOrWhiteSpace(request.BackgroundUrl)
                    ? null
                    : request.BackgroundUrl.Trim();
        }

        if (request.OfferImageUrl != null)
        {
            voucher.OfferImageUrl =
                string.IsNullOrWhiteSpace(request.OfferImageUrl)
                    ? null
                    : request.OfferImageUrl.Trim();
        }

        // Update book total face value

        var totalFaceValue = await CalculateTotalFaceValueAsync(
            book.Id,
            voucher.FaceValue,
            voucher.UsageLimit,
            voucher.Id,
            cancellationToken);

        if (totalFaceValue > 9_999_999.999m)
        {
            return BadRequest(new
            {
                code = "total_face_value_exceeded"
            });
        }

        book.TotalFaceValue = totalFaceValue;

        // ==============================
        // Record Admin Activity
        // ==============================

        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = adminId,

            ActorType = ActorType.Admin,

            AdminId = adminId,

            Action = "UPDATE_VOUCHER",

            EntityType = "Voucher",

            EntityId = voucher.Id.ToString(),

            Result = "SUCCESS",

            MetadataJson =
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    bookId,

                    Before = previousValues,

                    After = new
                    {
                        voucher.Title,
                        voucher.Description,
                        voucher.ProviderId,
                        voucher.DiscountType,
                        voucher.DiscountValue,
                        voucher.FaceValue,
                        voucher.UsageLimit,
                        voucher.ProviderQuota,
                        voucher.Terms,
                        voucher.DisplayOrder,
                        voucher.LogoUrl,
                        voucher.BackgroundUrl,
                        voucher.OfferImageUrl
                    }
                }),

            Ip = HttpContext.Connection
                .RemoteIpAddress?.ToString(),

            CreatedAt = DateTime.UtcNow
        });

        // Save changes

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            message = "Voucher updated successfully",

            voucher = new
            {
                voucher.Id,
                voucher.BookId,
                voucher.ProviderId,
                voucher.Title,
                voucher.Description,
                voucher.DiscountType,
                voucher.DiscountValue,
                voucher.FaceValue,
                voucher.UsageLimit,
                voucher.ProviderQuota,
                voucher.Terms,
                voucher.DisplayOrder,
                voucher.LogoUrl,
                voucher.BackgroundUrl,
                voucher.OfferImageUrl
            }
        });
    }

    // ==============================
    // Delete Voucher
    // ==============================

    [HttpDelete("{bookId:int:min(1)}/vouchers/{voucherId:int:min(1)}")]
    public async Task<IActionResult> DeleteVoucher(
        int bookId,
        int voucherId,
        CancellationToken cancellationToken)
    {
        // Get authenticated admin ID

        if (!int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out var adminId))
        {
            return Forbid();
        }

        // Start transaction

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        // Lock book

        var book = await LockBookAsync(
            bookId,
            cancellationToken);

        if (book == null)
        {
            return NotFound(new
            {
                code = "book_not_found"
            });
        }

        // Only allow deletion from draft books

        if (book.Status != BookStatus.Draft)
        {
            return Conflict(new
            {
                code = "book_must_be_draft"
            });
        }

        // Lock voucher

        var vouchers = await _db.Vouchers
            .FromSqlInterpolated(
                $"SELECT * FROM \"Vouchers\" WHERE \"Id\" = {voucherId} AND \"BookId\" = {bookId} FOR UPDATE")
            .AsTracking()
            .ToListAsync(cancellationToken);

        var voucher = vouchers.SingleOrDefault();

        if (voucher == null)
        {
            return NotFound(new
            {
                code = "voucher_not_found"
            });
        }

        // Check customer vouchers

        var hasCustomerVouchers =
            await _db.CustomerVouchers
                .AnyAsync(customerVoucher =>
                    customerVoucher.VoucherId == voucherId,
                    cancellationToken);

        if (hasCustomerVouchers)
        {
            return Conflict(new
            {
                code = "voucher_linked_to_customers"
            });
        }

        // Check WhatsApp message history

        var hasMessages = await _db.WhatsAppMessages
            .AnyAsync(message =>
                message.VoucherId == voucherId,
                cancellationToken);

        if (hasMessages)
        {
            return Conflict(new
            {
                code = "voucher_has_message_history"
            });
        }

        // Store voucher information before deletion

        var deletedVoucherTitle = voucher.Title;

        // Calculate remaining book face value

        var remainingFaceValue = await _db.Vouchers
            .Where(v =>
                v.BookId == bookId &&
                v.Id != voucherId)
            .SumAsync(v =>
                (decimal?)(v.FaceValue * v.UsageLimit),
                cancellationToken) ?? 0m;

        book.TotalFaceValue = remainingFaceValue;

        // Delete voucher

        _db.Vouchers.Remove(voucher);

        // ==============================
        // Record Admin Activity
        // ==============================

        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = adminId,

            ActorType = ActorType.Admin,

            AdminId = adminId,

            Action = "DELETE_VOUCHER",

            EntityType = "Voucher",

            EntityId = voucherId.ToString(),

            Result = "SUCCESS",

            MetadataJson =
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    bookId,

                    voucherId,

                    voucher.Title,

                    voucher.ProviderId,

                    voucher.DiscountType,

                    voucher.DiscountValue,

                    voucher.FaceValue,

                    voucher.UsageLimit,

                    voucher.ProviderQuota,

                    voucher.LogoUrl,

                    voucher.BackgroundUrl,

                    voucher.OfferImageUrl
                }),

            Ip = HttpContext.Connection
                .RemoteIpAddress?.ToString(),

            CreatedAt = DateTime.UtcNow
        });

        // Save changes

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            message = "Voucher deleted successfully",

            bookId,

            voucherId,

            title = deletedVoucherTitle,

            totalFaceValue = remainingFaceValue
        });
    }

    [HttpPut("{bookId:int}/publish")]
    public async Task<IActionResult> PublishBook(
        int bookId,
        CancellationToken cancellationToken)
    {
       

        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        var book = await LockBookAsync(bookId, cancellationToken);
        if (book is null)
        {
            return NotFound(new { code = "book_not_found" });
        }

        if (book.Status == BookStatus.Published)
        {
            return Ok(new { id = book.Id, status = book.Status });
        }

        if (book.Status != BookStatus.Draft)
        {
            return Conflict(new { code = "book_must_be_draft" });
        }

        if (book.SaleEndAt <= DateTime.UtcNow)
        {
            return Conflict(new { code = "sale_period_ended" });
        }

        var hasVoucher = await _db.Vouchers.AnyAsync(
            voucher => voucher.BookId == book.Id,
            cancellationToken);

        if (!hasVoucher)
        {
            return Conflict(new { code = "book_requires_voucher" });
        }

        book.Status = BookStatus.Published;

        await _db.SaveChangesAsync(cancellationToken);

        await SendBookPublishedNotificationsAsync(
            book,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Ok(new { id = book.Id, status = book.Status });
    }

    private async Task<Book?> LockBookAsync(
        int bookId,
        CancellationToken cancellationToken)
    {
        var books = await _db.Books
            .FromSqlInterpolated(
                $"SELECT * FROM \"Books\" WHERE \"Id\" = {bookId} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return books.SingleOrDefault();
    }

    // ==============================
    // Calculate Book Total Face Value
    // ==============================

    private async Task<decimal> CalculateTotalFaceValueAsync(
        int bookId,
        decimal faceValue,
        int usageLimit,
        int? excludedVoucherId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Vouchers
            .AsNoTracking()
            .Where(voucher => voucher.BookId == bookId);

        // Exclude old voucher value during update

        if (excludedVoucherId.HasValue)
        {
            query = query.Where(voucher =>
                voucher.Id != excludedVoucherId.Value);
        }

        var existingTotal = await query
            .SumAsync(voucher =>
                (decimal?)(voucher.FaceValue *
                voucher.UsageLimit),
                cancellationToken) ?? 0m;

        var newVoucherValue = faceValue * usageLimit;

        return existingTotal + newVoucherValue;
    }

    private static bool IsPositiveAmount(decimal value) =>
        value > 0 &&
        value <= 9_999_999.999m &&
        decimal.Round(value, 3) == value;

    private async Task SendBookPublishedNotificationsAsync(
    Book book,
    CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var dataJson = System.Text.Json.JsonSerializer.Serialize(
            new
            {
                bookId = book.Id,
                bookTitle = book.Title
            });

        var customerMessage =
            $"تم نشر دفتر عروض جديد بعنوان {book.Title}، اكتشف العروض الآن!";

        var providerMessage =
            $"تم نشر دفتر {book.Title} الذي يحتوي على عروض متجرك.";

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
            'book_published',
            'دفتر عروض جديد',
            {customerMessage},
            {dataJson},
            'in_app',
            'Sent',
            FALSE,
            {now},
            {now}
        FROM "Users" AS u
        WHERE u."IsCustomer" = TRUE
        AND u."Status" = 'Active'
        """,
            cancellationToken);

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
            pu."UserId",
            pu."Id",
            'provider_book_published',
            'تم نشر دفتر العروض',
            {providerMessage},
            {dataJson},
            'in_app',
            'Sent',
            FALSE,
            {now},
            {now}
        FROM "ProviderUsers" AS pu
        INNER JOIN "Providers" AS p
            ON p."Id" = pu."ProviderId"
        INNER JOIN "Users" AS u
            ON u."Id" = pu."UserId"
        WHERE pu."Status" = 'Active'
        AND p."Status" = 'Active'
        AND u."Status" = 'Active'
        AND EXISTS
        (
            SELECT 1
            FROM "Vouchers" AS v
            WHERE v."ProviderId" = pu."ProviderId"
            AND v."BookId" = {book.Id}
        )
        """,
            cancellationToken);
    }
}