using CouponBook.Data.Entities;
namespace CouponBook.Business.Sales;
public record PaymentInfo(int Id,string Provider,string PaymentUrl);
public record PurchaseStarted(int OrderId,string Status,decimal Subtotal,decimal Discount,decimal Amount,string Currency,PaymentInfo Payment);
public record WebhookOutcome(string Result,int OrderId,string Status);
public record OrderDto(int Id,int BookId,decimal Subtotal,decimal Discount,decimal Amount,string Currency,OrderStatus Status,bool IsGift,DateTime CreatedAt,DateTime? PaidAt);
public record MyCouponDto(int Id,string Code,string VoucherTitle,string ProviderName,int UsesRemaining,int UsageLimit,CustomerVoucherStatus Status,DateTime ExpiresAt);
public record MyBookDto(int Id,string Title,PurchasedBookStatus Status,DateTime PurchasedAt,DateTime ExpiresAt,string? GiftFrom,List<MyCouponDto> Coupons);
public record PaymentRef(string ProviderTxnId,decimal Amount);
public record PurchaseRequestData(string? PromoCode,bool IsGift,string? RecipientMobile,string? GiftMessage,string PaymentMethod="card");
public record PromoCodePreviewDto(
    int BookId,
    string BookTitle,
    int? PromoCodeId,
    string? PromoCode,
    decimal OriginalPrice,
    decimal DiscountAmount,
    decimal FinalPrice,
    string Currency
);

// ==============================
// Customer Purchase History
// ==============================

public record PurchaseHistoryItemDto(
    int Id,
    int BookId,
    string Title,
    string CoverUrl,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal Amount,
    string Currency,
    string PaymentMethod,
    string? DiscountCode,
    string Intent,
    string? GiftTo,
    DateTime BoughtAt,
    DateTime? ExpiresAt
);

public record PurchaseHistoryDto(
    int Total,
    int Page,
    int PageSize,
    int TotalPages,
    List<PurchaseHistoryItemDto> Items
);

// ==============================
// Purchase Receipt DTO
// ==============================

public record PurchaseReceiptDto(
    int OrderId,
    int BookId,
    string BookTitle,
    string CoverUrl,
    string Buyer,
    DateTime PurchasedAt,
    DateTime? ExpiresAt,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal Amount,
    string Currency,
    string? DiscountCode,
    string PaymentMethod,
    string Intent,
    string? RecipientPhone,
    string? GiftMessage,
    GiftStatus? GiftStatus
)
{
    public string OrderNumber =>
        $"ORD-{OrderId:D6}";
}

// ==============================
// Customer Redemption History
// ==============================

public record RedemptionHistoryItemDto(
    int RedemptionId,
    int CustomerVoucherId,
    int VoucherId,
    int PurchasedBookId,
    int BookId,
    string BookTitle,
    string VoucherTitle,
    int ProviderId,
    string ProviderName,
    string ProviderLogo,
    decimal SavedAmount,
    int UsageLimit,
    int UsesRemaining,
    DateTime RedeemedAt,
    DateTime ExpiresAt
);

public record CustomerRedemptionHistoryDto(
    int TotalUses,
    decimal TotalSavings,
    string Currency,
    int Page,
    int PageSize,
    int TotalPages,
    List<RedemptionHistoryItemDto> Items
);
