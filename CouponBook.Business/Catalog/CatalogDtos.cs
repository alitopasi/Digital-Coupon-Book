using CouponBook.Data.Entities;
namespace CouponBook.Business.Catalog;
public record CityDto(int Id,string NameAr,string NameEn);
public record CategoryDto(
    int Id,
    string NameAr,
    string NameEn,
    string Icon,
    string? IconImageUrl = null
);
public record ProviderDto(int Id,string Name,string LogoUrl,CategoryDto Category);
public record VoucherDto(
    int Id,
    string Title,
    string Description,
    DiscountType DiscountType,
    decimal? DiscountValue,
    decimal FaceValue,
    int UsageLimit,
    string Terms,
    ProviderDto Provider,

    // Voucher Images

    string? LogoUrl,
    string? BackgroundUrl,
    string? OfferImageUrl
);
public record BookListItemDto(
    int Id,
    string Title,
    string CoverUrl,
    CityDto City,
    decimal Price,
    string Currency,
    int ValidityDays,
    DateTime SaleEndAt,
    int VoucherCount,
    decimal TotalFaceValue,
    int CopiesLeft,
    BookStatus Status)
{
    public bool IsSoldOut =>
        Status == BookStatus.SoldOut ||
        CopiesLeft <= 0;

    public bool CanPurchase =>
        Status == BookStatus.Published &&
        CopiesLeft > 0;
}
public record BookDetailDto(
    int Id,
    string Title,
    string Description,
    string CoverUrl,
    CityDto City,
    decimal Price,
    string Currency,
    int ValidityDays,
    DateTime SaleStartAt,
    DateTime SaleEndAt,
    decimal TotalFaceValue,
    int CopiesLeft,
    List<VoucherDto> Vouchers,
    BookStatus Status)
{
    public bool IsSoldOut =>
        Status == BookStatus.SoldOut ||
        CopiesLeft <= 0;

    public bool CanPurchase =>
        Status == BookStatus.Published &&
        CopiesLeft > 0;
}

// ==============================
// Provider Offer DTO
// ==============================

public record ProviderOfferDto(
    int VoucherId,
    int BookId,
    string BookTitle,
    string Title,
    string Description,
    DiscountType DiscountType,
    decimal? DiscountValue,
    decimal FaceValue,
    int UsageLimit,
    string Terms,
    string? LogoUrl,
    string? BackgroundUrl,
    string? OfferImageUrl
);

// ==============================
// Provider Details DTO
// ==============================

public record ProviderDetailsDto(
    int Id,
    string Name,
    string LogoUrl,
    string Phone,
    string WorkingHours,
    string? Address,
    string? MapLink,
    CategoryDto Category,
    int TotalOffers,
    List<ProviderOfferDto> Offers
);
