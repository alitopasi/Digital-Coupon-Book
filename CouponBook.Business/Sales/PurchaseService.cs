using System.Security.Cryptography;
using CouponBook.Business.Auth;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Business.Sales;

public interface IPurchaseService
{
    Task<ServiceResult<PurchaseStarted>> StartPurchaseAsync(int userId, int bookId, PurchaseRequestData? request = null);
    Task<ServiceResult<WebhookOutcome>> HandleWebhookAsync(string rawBody, string? signature, string? ip);
    Task<ServiceResult<string>> RefundPaymentAsync(int paymentId, string reason, int? adminUserId, string? ip);
    Task<OrderDto?> GetOrderAsync(int userId, int orderId);
    Task<PurchaseReceiptDto?> GetPurchaseReceiptAsync(
    int userId,
    int orderId,
    CancellationToken cancellationToken = default);
    Task<List<MyBookDto>> GetMyBooksAsync(int userId);
    Task<PurchaseHistoryDto> GetPurchaseHistoryAsync(
    int userId,
    int page = 1,
    int pageSize = 25,
    CancellationToken cancellationToken = default);
    Task<PaymentRef?> GetOwnPaymentAsync(int userId, int paymentId);
    Task<ServiceResult<PromoCodePreviewDto>> ValidatePromoCodeAsync(
    int userId,
    int bookId,
    string promoCode,
    CancellationToken cancellationToken = default);
    Task<CustomerRedemptionHistoryDto>
    GetCustomerRedemptionHistoryAsync(
        int userId,
        int? customerVoucherId = null,
        int? purchasedBookId = null,
        int page = 1,
        int pageSize = 25,
        CancellationToken cancellationToken = default);
}

public class PurchaseService : IPurchaseService
{
    private static readonly HashSet<string> AllowedPaymentErrorReasons = new(StringComparer.OrdinalIgnoreCase)
    {
        "duplicate_charge",
        "gateway_error",
        "amount_mismatch",
        "sold_out_after_payment",
        "payment_error"
    };

    private readonly AppDbContext _db;
    private readonly IPaymentProvider _provider;
    public PurchaseService(AppDbContext db, IPaymentProvider provider)
    {
        _db = db;
        _provider = provider;
    }

    private async Task LockPromoCodeAsync(
        string promoCode,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = promoCode
            .Trim()
            .ToUpperInvariant();

        await _db.PromoCodes
            .FromSqlInterpolated(
                $"SELECT * FROM \"PromoCodes\" WHERE UPPER(\"Code\") = {normalizedCode} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }
    private async Task<string?> CheckPromoUsageAsync(PromoCode promo,int userId,int? excludedOrderId = null,CancellationToken cancellationToken = default)
    {
        var reservationStart = DateTime.UtcNow
    .AddMinutes(-PromoCodeSettings.ReservationMinutes);

        var orders = _db.Orders
            .AsNoTracking()
            .Where(o =>
                o.PromoCodeId == promo.Id &&
                (
                    o.Status == OrderStatus.Paid ||

                    (o.Status == OrderStatus.Pending &&
                     o.CreatedAt > reservationStart)
                ));

        // Exclude current order during payment confirmation
        if (excludedOrderId.HasValue)
        {
            orders = orders.Where(
                o => o.Id != excludedOrderId.Value);
        }

        // Check total usage limit
        var totalUsed = await orders
            .CountAsync(cancellationToken);

        if (totalUsed >= promo.TotalUsageLimit)
        {
            return "promo_total_limit_reached";
        }

        // Check per-customer usage limit
        var customerUsed = await orders
            .CountAsync(
                o => o.BuyerUserId == userId,
                cancellationToken);

        if (customerUsed >= promo.PerCustomerLimit)
        {
            return "promo_customer_limit_reached";
        }

        return null;
    }

    public async Task<ServiceResult<PromoCodePreviewDto>>
        ValidatePromoCodeAsync(
            int userId,
            int bookId,
            string promoCode,
            CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(promoCode))
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail("promo_code_required");
        }

        return await CalculatePriceAsync(
            userId,
            bookId,
            promoCode,
            cancellationToken);
    }



    private async Task<ServiceResult<PromoCodePreviewDto>>
        CalculatePriceAsync(
            int userId,
            int bookId,
            string? promoCode,
            CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        // Check book availability
        var book = await _db.Books
            .AsNoTracking()
            .Include(b => b.Vouchers)
            .FirstOrDefaultAsync(
                b => b.Id == bookId &&
                     (b.Status == BookStatus.Published ||
                      b.Status == BookStatus.SoldOut) &&
                     b.SaleStartAt <= now &&
                     b.SaleEndAt >= now,
                cancellationToken);

        if (book == null || book.Vouchers.Count == 0)
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail("book_unavailable");
        }

        // Prevent purchasing sold-out books

        if (book.Status == BookStatus.SoldOut)
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail("sold_out");
        }

        // Check book quota
        var sold = await _db.PurchasedBooks
            .CountAsync(
                x => x.BookId == bookId &&
                     x.Status != PurchasedBookStatus.Refunded,
                cancellationToken);

        if (book.Vouchers.Any(v => sold >= v.ProviderQuota))
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail("sold_out");
        }

        // Purchase without promo code
        if (string.IsNullOrWhiteSpace(promoCode))
        {
            return ServiceResult<PromoCodePreviewDto>
                .Ok(new PromoCodePreviewDto(
                    book.Id,
                    book.Title,
                    null,
                    null,
                    book.Price,
                    0m,
                    book.Price,
                    book.Currency));
        }

        // Normalize promo code
        var normalizedCode = promoCode
            .Trim()
            .ToUpperInvariant();

        // Find promo code
        var promo = await _db.PromoCodes
            .AsNoTracking()
            .Include(p => p.Books)
            .FirstOrDefaultAsync(
                p => p.Code.ToUpper() == normalizedCode,
                cancellationToken);

        // Check promo code existence
        if (promo == null)
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail("promo_not_found");
        }

        // Check promo code status
        if (!promo.IsActive)
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail("promo_inactive");
        }

        // Check start date
        if (promo.ValidFrom > now)
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail("promo_not_started");
        }

        // Check expiration date
        if (promo.ValidTo < now)
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail("promo_expired");
        }

        // Check book eligibility
        if (promo.Books.Count > 0 &&
            !promo.Books.Any(b => b.BookId == bookId))
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail("promo_book_not_eligible");
        }

        // Check discount value
        if (promo.DiscountValue <= 0 ||
            !Enum.IsDefined(promo.DiscountType))
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail("invalid_discount_value");
        }

        // Check promo code usage and active reservations
        var usageError = await CheckPromoUsageAsync(
            promo,
            userId,
            null,
            cancellationToken);

        if (usageError != null)
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail(usageError);
        }

        // Calculate discount
        decimal discount;

        if (promo.DiscountType ==
            PromoDiscountType.Percentage)
        {
            discount = Math.Round(
                book.Price * (promo.DiscountValue / 100m),
                3);
        }
        else
        {
            discount = promo.DiscountValue;
        }

        // Check discount after rounding
        if (discount <= 0)
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail("invalid_discount_value");
        }

        // Calculate final price
        var finalPrice = book.Price - discount;

        // Prevent zero or negative price
        if (finalPrice <= 0)
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail("promo_zero_price");
        }

        // Return calculated price
        return ServiceResult<PromoCodePreviewDto>
            .Ok(new PromoCodePreviewDto(
                book.Id,
                book.Title,
                promo.Id,
                promo.Code,
                book.Price,
                discount,
                finalPrice,
                book.Currency));
    }

    public async Task<ServiceResult<PurchaseStarted>>
    StartPurchaseAsync(
        int userId,
        int bookId,
        PurchaseRequestData? request = null)
    {
        request ??= new PurchaseRequestData(
            null,
            false,
            null,
            null,
            "card");

        // Start transaction before checking promo code
        await using var tx =
            await _db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted);

        // Validate gift recipient before locking accounts
        string? recipientMobile = null;
        int? recipientUserId = null;

        if (request.IsGift)
        {
            if (string.IsNullOrWhiteSpace(request.RecipientMobile))
            {
                return ServiceResult<PurchaseStarted>
                    .Fail("gift_mobile_required");
            }

            recipientMobile = AdminActivation.NormalizeMobile(
                request.RecipientMobile);

            if (!AdminActivation.IsValidMobile(recipientMobile))
            {
                return ServiceResult<PurchaseStarted>
                    .Fail("invalid_recipient_mobile");
            }

            var localMobile = "0" + recipientMobile[4..];

            var internationalMobile =
                recipientMobile.TrimStart('+');

            var matchingRecipients = await _db.Users
                .AsNoTracking()
                .Where(u =>
                    u.PhoneNumber == recipientMobile ||
                    u.PhoneNumber == localMobile ||
                    u.PhoneNumber == internationalMobile)
                .Select(u => u.Id)
                .Take(2)
                .ToListAsync();

            if (matchingRecipients.Count > 1)
            {
                return ServiceResult<PurchaseStarted>
                    .Fail("ambiguous_recipient_mobile");
            }

            if (matchingRecipients.Count == 1)
            {
                recipientUserId = matchingRecipients[0];
            }
        }

        // Lock accounts in a consistent order
        var secondUserId = recipientUserId ?? userId;

        var lockedUsers = await _db.Users
            .FromSqlInterpolated(
                $"""
        SELECT *
        FROM "Users"
        WHERE "Id" IN ({userId}, {secondUserId})
        ORDER BY "Id"
        FOR UPDATE
        """)
            .AsNoTracking()
            .ToListAsync();

        var lockedCustomer = lockedUsers
            .SingleOrDefault(u => u.Id == userId);

        if (lockedCustomer is null ||
            lockedCustomer.DeletedAt.HasValue ||
            lockedCustomer.Status != UserStatus.Active ||
            !lockedCustomer.IsCustomer)
        {
            return ServiceResult<PurchaseStarted>
                .Fail("customer_account_unavailable");
        }

        // Validate existing recipient after locking
        if (recipientUserId.HasValue)
        {
            var lockedRecipient = lockedUsers
                .SingleOrDefault(
                    u => u.Id == recipientUserId.Value);

            if (lockedRecipient is null ||
                lockedRecipient.DeletedAt.HasValue ||
                lockedRecipient.Status != UserStatus.Active ||
                !lockedRecipient.IsCustomer ||
                string.IsNullOrWhiteSpace(
                    lockedRecipient.PhoneNumber) ||
                AdminActivation.NormalizeMobile(
                    lockedRecipient.PhoneNumber) != recipientMobile)
            {
                return ServiceResult<PurchaseStarted>
                    .Fail("gift_recipient_unavailable");
            }

            recipientMobile = lockedRecipient.PhoneNumber;
        }

        // Lock promo code before checking usage
        if (!string.IsNullOrWhiteSpace(request.PromoCode))
        {
            await LockPromoCodeAsync(request.PromoCode);
        }

        // Recalculate price after acquiring the lock
        var priceResult = await CalculatePriceAsync(
            userId,
            bookId,
            request.PromoCode);

        if (!priceResult.Succeeded ||
            priceResult.Value == null)
        {
            return ServiceResult<PurchaseStarted>
                .Fail(
                    priceResult.ErrorCode
                    ?? "price_calculation_failed");
        }

        var pricing = priceResult.Value;

       
        var method = string.IsNullOrWhiteSpace(request.PaymentMethod)
            ? "card"
            : request.PaymentMethod.Trim().ToLowerInvariant();

        var order = new Order
        {
            BuyerUserId = userId,

            BookId = bookId,

            PromoCodeId = pricing.PromoCodeId,

            Subtotal = pricing.OriginalPrice,

            DiscountAmount = pricing.DiscountAmount,

            Amount = pricing.FinalPrice,

            Currency = pricing.Currency,

            PaymentMethod = method,

            IsGift = request.IsGift
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        if (request.IsGift && recipientMobile is not null)
        {
            _db.Gifts.Add(new Gift
            {
                OrderId = order.Id,
                SenderUserId = userId,
                RecipientMobile = recipientMobile,
                Message = request.GiftMessage
            });
        }

        var session = _provider.CreateSession(order.Id, order.Amount, order.Currency);

        var payment = new Payment
        {
            OrderId = order.Id,
            Provider = _provider.Name,
            GatewayReference = session.ProviderTxnId,
            Amount = order.Amount,
            Method = method,
            IdempotencyKey = Guid.NewGuid().ToString("N")
        };

        _db.Payments.Add(payment);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return ServiceResult<PurchaseStarted>.Ok(new PurchaseStarted(
            order.Id,
            order.Status.ToString(),
            order.Subtotal,
            order.DiscountAmount,
            order.Amount,
            order.Currency,
            new (payment.Id, payment.Provider, session.PaymentUrl)));
    }

    public async Task<ServiceResult<WebhookOutcome>> HandleWebhookAsync(string rawBody, string? signature, string? ip)
    {
        WebhookPayload payload;
        try
        {
            payload = _provider.VerifyWebhook(rawBody, signature);
        }
        catch (WebhookRejectedException ex)
        {
            Audit(null, "PAYMENT_WEBHOOK", "Payment", "", "REJECTED", ex.Message, ip);
            await _db.SaveChangesAsync();
            return ServiceResult<WebhookOutcome>.Fail("webhook_rejected", new[] { ex.Message });
        }

        return await ProcessAsync(payload, ip);
    }

    private async Task<ServiceResult<WebhookOutcome>> ProcessAsync(WebhookPayload payload, string? ip)
    {
        var succeeded = payload.Status.Equals("SUCCEEDED", StringComparison.OrdinalIgnoreCase);
        var failed = payload.Status.Equals("FAILED", StringComparison.OrdinalIgnoreCase);

        if (!succeeded && !failed)
            return ServiceResult<WebhookOutcome>.Fail("invalid_status");

        await using var tx = await _db.Database.BeginTransactionAsync();

        var payment = (await _db.Payments
            .FromSqlInterpolated($"SELECT * FROM \"Payments\" WHERE \"Provider\"={_provider.Name} AND \"GatewayReference\"={payload.ProviderTxnId} FOR UPDATE")
            .ToListAsync()).FirstOrDefault();

        if (payment is null)
            return ServiceResult<WebhookOutcome>.Fail("unknown_transaction");

        var order = await _db.Orders
            .Include(x => x.Book).ThenInclude(x => x.Vouchers)
            .Include(x => x.Gift)
            .FirstAsync(x => x.Id == payment.OrderId);

        if (payment.Status != PaymentStatus.Pending)
            return ServiceResult<WebhookOutcome>.Ok(new WebhookOutcome("duplicate", order.Id, order.Status.ToString()));

        if (payload.Amount != payment.Amount)
        {
            Audit(order.BuyerUserId, "PAYMENT_WEBHOOK", "Payment", payment.Id.ToString(), "AMOUNT_MISMATCH",
                $"expected={payment.Amount},actual={payload.Amount}", ip);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return ServiceResult<WebhookOutcome>.Fail("amount_mismatch");
        }

        payment.RawResponse = $"status={payload.Status};amount={payload.Amount}";

        if (failed)
        {
            payment.Status = PaymentStatus.Failed;
            order.Status = OrderStatus.Failed;
            Audit(order.BuyerUserId, "PAYMENT_WEBHOOK", "Order", order.Id.ToString(), "FAILED", null, ip);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return ServiceResult<WebhookOutcome>.Ok(new WebhookOutcome("processed", order.Id, order.Status.ToString()));
        }
        if (order.PromoCodeId.HasValue)
        {
            // Lock promo code during payment confirmation
            var promoCodes = await _db.PromoCodes
                .FromSqlInterpolated(
                    $"SELECT * FROM \"PromoCodes\" WHERE \"Id\" = {order.PromoCodeId.Value} FOR UPDATE")
                .AsNoTracking()
                .ToListAsync();

            var promo = promoCodes.SingleOrDefault();

            string? promoError = null;

            if (promo == null)
            {
                promoError = "promo_not_found";
            }
            else
            {
                // Exclude current order from usage calculation
                promoError = await CheckPromoUsageAsync(
                    promo,
                    order.BuyerUserId,
                    order.Id);
            }

            if (promoError != null)
            {
                // Mock payment refund
                if (_provider is MockPaymentProvider)
                {
                    var refundTime = DateTime.UtcNow;

                    payment.Status = PaymentStatus.Refunded;

                    payment.RefundedAt = refundTime;

                    payment.RefundReason = promoError;

                    order.Status = OrderStatus.Refunded;

                    Audit(
                        order.BuyerUserId,
                        "PAYMENT_AUTO_REFUND",
                        "Order",
                        order.Id.ToString(),
                        "REFUNDED",
                        promoError,
                        ip);

                    await _db.SaveChangesAsync();

                    await tx.CommitAsync();

                    return ServiceResult<WebhookOutcome>.Ok(
                        new WebhookOutcome(
                            "refunded_promo_limit",
                            order.Id,
                            order.Status.ToString()));
                }

                // Real payment provider requires refund handling
                Audit(
                    order.BuyerUserId,
                    "PROMO_PAYMENT_CONFLICT",
                    "Order",
                    order.Id.ToString(),
                    "REQUIRES_REVIEW",
                    promoError,
                    ip);

                await _db.SaveChangesAsync();

                await tx.CommitAsync();

                return ServiceResult<WebhookOutcome>
                    .Fail("promo_payment_requires_review");
            }
        }

        // قفل صف الكتاب للتحقق الآمن من الكوتا قبل التفعيل
        _ = await _db.Books
            .FromSqlInterpolated($"SELECT * FROM \"Books\" WHERE \"Id\"={order.BookId} FOR UPDATE")
            .ToListAsync();

        var activeOrSoldCount = await _db.PurchasedBooks
            .CountAsync(x => x.BookId == order.BookId && x.Status != PurchasedBookStatus.Refunded);

        if (order.Book.Vouchers.Count == 0 || order.Book.Vouchers.Any(v => activeOrSoldCount >= v.ProviderQuota))
        {
            var now = DateTime.UtcNow;
            payment.Status = PaymentStatus.Refunded;
            payment.RefundedAt = now;
            payment.RefundReason = "sold_out_after_payment";
            order.Status = OrderStatus.Refunded;

            Audit(order.BuyerUserId, "PAYMENT_AUTO_REFUND", "Order", order.Id.ToString(), "REFUNDED",
                "sold_out_after_payment", ip);

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return ServiceResult<WebhookOutcome>.Ok(new WebhookOutcome("refunded_sold_out", order.Id, order.Status.ToString()));
        }

        var paidAt = DateTime.UtcNow;
        payment.Status = PaymentStatus.Paid;
        payment.PaidAt = paidAt;
        order.Status = OrderStatus.Paid;
        order.PaidAt = paidAt;

        await ActivateAsync(order, paidAt);

        Audit(
    order.BuyerUserId,
    "PAYMENT_WEBHOOK",
    "Order",
    order.Id.ToString(),
    "SUCCESS",
    null,
    ip);

        await _db.SaveChangesAsync();

        // Refresh book inventory after successful payment

        await RefreshBookInventoryStatusAsync(order.BookId);

        await SendProviderQuotaNotificationsAsync(
    order.BookId,
    activeOrSoldCount + 1);

        await tx.CommitAsync();

        return ServiceResult<WebhookOutcome>.Ok(new WebhookOutcome("processed", order.Id, order.Status.ToString()));
    }

    public async Task<ServiceResult<string>> RefundPaymentAsync(
        int paymentId,
        string reason,
        int? adminUserId,
        string? ip)
    {
        var cleanReason = (reason ?? "").Trim().ToLowerInvariant();
        if (!AllowedPaymentErrorReasons.Contains(cleanReason))
        {
            Audit(adminUserId, "PAYMENT_REFUND", "Payment", paymentId.ToString(), "REJECTED",
                $"disallowed_reason:{reason}", ip);
            await _db.SaveChangesAsync();
            return ServiceResult<string>.Fail("refund_only_allowed_for_payment_errors");
        }

        await using var tx = await _db.Database.BeginTransactionAsync();

        var payment = (await _db.Payments
            .FromSqlInterpolated($"SELECT * FROM \"Payments\" WHERE \"Id\"={paymentId} FOR UPDATE")
            .ToListAsync()).FirstOrDefault();

        if (payment is null)
            return ServiceResult<string>.Fail("payment_not_found");

        if (payment.Status == PaymentStatus.Refunded)
            return ServiceResult<string>.Ok("already_refunded");

        if (payment.Status != PaymentStatus.Paid)
            return ServiceResult<string>.Fail("payment_not_refundable");

        // ==============================
        // Lock Purchased Book
        // ==============================

        var purchasedBooks = await _db.PurchasedBooks
            .FromSqlInterpolated(
                $"SELECT * FROM \"PurchasedBooks\" WHERE \"OrderId\" = {payment.OrderId} FOR UPDATE")
            .AsTracking()
            .ToListAsync();

        var purchasedBook = purchasedBooks.SingleOrDefault();

        // ==============================
        // Lock Customer Vouchers
        // ==============================

        if (purchasedBook is not null)
        {
            var lockedVouchers = await _db.CustomerVouchers
                .FromSqlInterpolated(
                    $"SELECT * FROM \"CustomerVouchers\" WHERE \"PurchasedBookId\" = {purchasedBook.Id} ORDER BY \"Id\" FOR UPDATE")
                .AsTracking()
                .ToListAsync();

            // Check whether any voucher has been used

            if (lockedVouchers.Any(voucher =>
                voucher.UsesRemaining <
                voucher.UsageLimitSnapshot))
            {
                return ServiceResult<string>.Fail(
                    "voucher_already_redeemed");
            }

            purchasedBook.Vouchers = lockedVouchers;
        }

        var order = await _db.Orders.FirstAsync(x => x.Id == payment.OrderId);
        var now = DateTime.UtcNow;

        payment.Status = PaymentStatus.Refunded;
        payment.RefundedAt = now;
        payment.RefundReason = cleanReason;

        order.Status = OrderStatus.Refunded;

        if (purchasedBook is not null)
        {
            purchasedBook.Status = PurchasedBookStatus.Refunded;
            foreach (var cv in purchasedBook.Vouchers)
            {
                cv.Status = CustomerVoucherStatus.Expired;
                cv.UsesRemaining = 0;
            }
        }

        Audit(
     adminUserId,
     "PAYMENT_REFUND",
     "Payment",
     payment.Id.ToString(),
     "REFUNDED",
     cleanReason,
     ip);

        await _db.SaveChangesAsync();

        // Refresh book inventory after refund

        await RefreshBookInventoryStatusAsync(order.BookId);

        await tx.CommitAsync();

        return ServiceResult<string>.Ok("refunded");
    }

    private async Task ActivateAsync(Order order, DateTime purchasedAt)
    {
        int? ownerId = order.IsGift ? null : order.BuyerUserId;

        if (order.IsGift && order.Gift is not null)
        {
            var normalizedRecipientMobile = AccountService.NormalizeMobile(order.Gift.RecipientMobile);
            order.Gift.RecipientMobile = normalizedRecipientMobile;

            var recipient = await _db.Users
                .FirstOrDefaultAsync(x => x.PhoneNumber == normalizedRecipientMobile);

            if (recipient is not null)
            {
                ownerId = recipient.Id;
                order.Gift.RecipientUserId = recipient.Id;
                order.Gift.Status = GiftStatus.Claimed;
                order.Gift.ClaimedAt = purchasedAt;

                _db.Notifications.Add(new Notification
                {
                    UserId = order.Gift.SenderUserId,
                    Type = "gift_claimed",
                    Title = "Gift claimed",
                    Body = $"{recipient.FullName} claimed your gift of '{order.Book.Title}'."
                });
            }

            _db.ActivityLogs.Add(new ActivityLog
            {
                ActorId = order.BuyerUserId,

                ActorType = ActorType.Customer,

                Action = "GIFT_DISPATCH",

                EntityType = "Gift",

                EntityId = order.Gift.Id.ToString(),

                Result = recipient is not null
         ? "CLAIMED_ON_ACTIVATION"
         : "PENDING_CLAIM",

                CreatedAt = DateTime.UtcNow
            });
        }

        var expiresAt = purchasedAt.AddDays(order.Book.ValidityDays);

        var pb = new PurchasedBook
        {
            OwnerUserId = ownerId,
            BookId = order.BookId,
            OrderId = order.Id,
            GiftId = order.Gift?.Id,
            Status = PurchasedBookStatus.Active,
            PurchasedAt = purchasedAt,
            ExpiresAt = expiresAt,
            BookTitleSnapshot = order.Book.Title,
            PriceSnapshot = order.Amount,
            Vouchers = order.Book.Vouchers.Select(v => new CustomerVoucher
            {
                VoucherId = v.Id,
                Code = GenerateCode(),
                UsageLimitSnapshot = v.UsageLimit,
                UsesRemaining = v.UsageLimit,
                FaceValueSnapshot = v.FaceValue,
                TitleSnapshot = v.Title,
                TermsSnapshot = v.Terms,
                Status = CustomerVoucherStatus.Available,
                ExpiresAt = expiresAt
            }).ToList()
        };

        _db.PurchasedBooks.Add(pb);

        if (ownerId is not null)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = ownerId.Value,
                Type = order.IsGift ? "gift_received" : "purchase_confirmed",
                Title = order.IsGift ? "Gift received" : "Purchase confirmed",
                Body = $"{order.Book.Title} is now active."
            });
        }
    }

    private static string GenerateCode() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(24))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

    // ==============================
    // Refresh Book Inventory Status
    // ==============================

    private async Task RefreshBookInventoryStatusAsync(
        int bookId)
    {
        // Lock book during inventory update

        var books = await _db.Books
            .FromSqlInterpolated(
                $"SELECT * FROM \"Books\" WHERE \"Id\" = {bookId} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync();

        var book = books.SingleOrDefault();

        if (book == null)
        {
            return;
        }

        // Ignore draft and unpublished books

        if (book.Status != BookStatus.Published &&
            book.Status != BookStatus.SoldOut)
        {
            return;
        }

        // Calculate minimum provider quota

        var minimumQuota = await _db.Vouchers
            .Where(voucher =>
                voucher.BookId == bookId)
            .MinAsync(voucher =>
                (int?)voucher.ProviderQuota);

        if (!minimumQuota.HasValue)
        {
            return;
        }

        // Calculate sold copies

        var soldCopies = await _db.PurchasedBooks
            .CountAsync(purchasedBook =>
                purchasedBook.BookId == bookId &&
                purchasedBook.Status !=
                    PurchasedBookStatus.Refunded);

        // Calculate remaining copies

        var copiesLeft = Math.Max(
            0,
            minimumQuota.Value - soldCopies);

        var now = DateTime.UtcNow;

        var newStatus = book.Status;

        // Mark book as sold out

        if (copiesLeft == 0 &&
            book.Status == BookStatus.Published)
        {
            newStatus = BookStatus.SoldOut;
        }

        // Restore availability after refund

        else if (copiesLeft > 0 &&
                 book.Status == BookStatus.SoldOut &&
                 book.SaleStartAt <= now &&
                 book.SaleEndAt >= now)
        {
            newStatus = BookStatus.Published;
        }

        // Prevent unnecessary updates

        if (newStatus == book.Status)
        {
            return;
        }

        // Update book status

        await _db.Books
            .Where(b => b.Id == bookId)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    b => b.Status,
                    newStatus));

        // Record system activity

        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorType = ActorType.System,

            Action = newStatus == BookStatus.SoldOut
                ? "BOOK_SOLD_OUT"
                : "BOOK_BACK_IN_STOCK",

            EntityType = "Book",

            EntityId = bookId.ToString(),

            Result = "SUCCESS",

            MetadataJson =
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    bookId,

                    previousStatus = book.Status.ToString(),

                    newStatus = newStatus.ToString(),

                    minimumQuota,

                    soldCopies,

                    copiesLeft
                }),

            CreatedAt = now
        });

        await _db.SaveChangesAsync();
    }

    private void Audit(
    int? uid,
    string action,
    string type,
    string id,
    string result,
    string? reason = null,
    string? ip = null)
    {
        var isAdminAction =
    action == "PAYMENT_REFUND" &&
    uid.HasValue &&
    uid.Value > 0;

        if (action == "PAYMENT_WEBHOOK" &&
            result == "REJECTED")
        {
            reason = "webhook_rejected";
        }

        if (action == "PAYMENT_REFUND" &&
            result == "REJECTED")
        {
            reason = "disallowed_refund_reason";
        }

        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorType = isAdminAction
                ? ActorType.Admin
                : ActorType.System,

            ActorId = isAdminAction
                ? uid
                : null,

            AdminId = isAdminAction
                ? uid
                : null,

            Action = action,

            EntityType = type,

            EntityId = id,

            Result = result,

            Reason = reason,

            Ip = isAdminAction ? ip : null,

            MetadataJson = !isAdminAction && uid.HasValue
                ? System.Text.Json.JsonSerializer.Serialize(
                    new
                    {
                        customerId = uid.Value
                    })
                : null,

            CreatedAt = DateTime.UtcNow
        });
    }

    public Task<OrderDto?> GetOrderAsync(int uid, int oid) =>
        _db.Orders.AsNoTracking()
            .Where(x => x.Id == oid && x.BuyerUserId == uid)
            .Select(x => new OrderDto(
                x.Id, x.BookId, x.Subtotal, x.DiscountAmount, x.Amount,
                x.Currency, x.Status, x.IsGift, x.CreatedAt, x.PaidAt))
            .FirstOrDefaultAsync();

    // ==============================
    // Get Customer Redemption History
    // ==============================

    public async Task<CustomerRedemptionHistoryDto>
        GetCustomerRedemptionHistoryAsync(
            int userId,
            int? customerVoucherId = null,
            int? purchasedBookId = null,
            int page = 1,
            int pageSize = 25,
            CancellationToken cancellationToken = default)
    {
        // Get successful customer redemptions

        var query = _db.Redemptions
            .AsNoTracking()
            .Where(redemption =>
                redemption.CustomerVoucher
                    .PurchasedBook.OwnerUserId == userId &&

                redemption.Status == RedemptionStatus.Used &&

                redemption.ReversedAt == null);

        // ==============================
        // Filter by customer voucher
        // ==============================

        if (customerVoucherId.HasValue)
        {
            query = query.Where(redemption =>
                redemption.CustomerVoucherId ==
                    customerVoucherId.Value);
        }

        // ==============================
        // Filter by purchased book
        // ==============================

        if (purchasedBookId.HasValue)
        {
            query = query.Where(redemption =>
                redemption.CustomerVoucher
                    .PurchasedBookId == purchasedBookId.Value);
        }

        // ==============================
        // Calculate total uses
        // ==============================

        var totalUses = await query
            .CountAsync(cancellationToken);

        // ==============================
        // Calculate total savings
        // ==============================

        var totalSavings = await query
            .SumAsync(redemption =>
                (decimal?)redemption.FaceValueSnapshot,
                cancellationToken) ?? 0m;

        // ==============================
        // Get redemption history
        // ==============================

        var items = await query
            .OrderByDescending(redemption =>
                redemption.RedeemedAt)
            .ThenByDescending(redemption =>
                redemption.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(redemption =>
                new RedemptionHistoryItemDto(

                    // Redemption information

                    redemption.Id,

                    redemption.CustomerVoucherId,

                    redemption.CustomerVoucher.VoucherId,

                    // Book information

                    redemption.CustomerVoucher
                        .PurchasedBookId,

                    redemption.CustomerVoucher
                        .PurchasedBook.BookId,

                    redemption.CustomerVoucher
                        .PurchasedBook.BookTitleSnapshot,

                    // Voucher information

                    redemption.CustomerVoucher
                        .TitleSnapshot,

                    // Provider information

                    redemption.ProviderId,

                    redemption.Provider.Name,

                    redemption.Provider.LogoUrl,

                    // Savings information

                    redemption.FaceValueSnapshot,

                    // Usage information

                    redemption.CustomerVoucher
                        .UsageLimitSnapshot,

                    redemption.CustomerVoucher
                        .UsesRemaining,

                    redemption.RedeemedAt,

                    redemption.CustomerVoucher
                        .ExpiresAt
                ))
            .ToListAsync(cancellationToken);

        // ==============================
        // Return results
        // ==============================

        return new CustomerRedemptionHistoryDto(
            totalUses,
            totalSavings,
            "JOD",
            page,
            pageSize,
            (int)Math.Ceiling(
                (double)totalUses / pageSize),
            items
        );
    }

    // ==============================
    // Get Purchase Receipt
    // ==============================

    public async Task<PurchaseReceiptDto?>
        GetPurchaseReceiptAsync(
            int userId,
            int orderId,
            CancellationToken cancellationToken = default)
    {
        var receipt = await _db.Orders
            .AsNoTracking()
            .Where(order =>
                order.Id == orderId &&
                order.BuyerUserId == userId &&
                order.Status == OrderStatus.Paid)
            .Select(order => new PurchaseReceiptDto(

                // Order information

                order.Id,

                order.BookId,

                // Original book title

                order.PurchasedBook != null
                    ? order.PurchasedBook.BookTitleSnapshot
                    : order.Book.Title,

                order.Book.CoverUrl,

                // Buyer information

                order.Buyer.FullName,

                // Purchase dates

                order.PaidAt ?? order.CreatedAt,

                order.PurchasedBook != null
                    ? order.PurchasedBook.ExpiresAt
                    : (DateTime?)null,

                // Financial information

                order.Subtotal,

                order.DiscountAmount,

                order.Amount,

                order.Currency,

                // Promo code

                order.PromoCode != null
                    ? order.PromoCode.Code
                    : null,

                // Payment method

                order.PaymentMethod == "apple_pay"
                    ? "apple-pay"
                    : order.PaymentMethod,

                // Purchase intent

                order.IsGift ? "gift" : "buy",

                // Gift information

                order.IsGift && order.Gift != null
                    ? order.Gift.RecipientMobile
                    : null,

                order.IsGift && order.Gift != null
                    ? order.Gift.Message
                    : null,

                order.IsGift && order.Gift != null
                    ? (GiftStatus?)order.Gift.Status
                    : null
            ))
            .SingleOrDefaultAsync(cancellationToken);

        return receipt;
    }

    // ==============================
    // Get Customer Purchase History
    // ==============================

    public async Task<PurchaseHistoryDto>
        GetPurchaseHistoryAsync(
            int userId,
            int page = 1,
            int pageSize = 25,
            CancellationToken cancellationToken = default)
    {
        // Get successful customer purchases

        var query = _db.Orders
            .AsNoTracking()
            .Where(order =>
                order.BuyerUserId == userId &&
                order.Status == OrderStatus.Paid);

        // Count purchases

        var total = await query
            .CountAsync(cancellationToken);

        // Get purchase history

        var purchases = await query
            .OrderByDescending(order =>
                order.PaidAt ?? order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(order => new PurchaseHistoryItemDto(

                order.Id,

                order.BookId,

                order.PurchasedBook != null
                    ? order.PurchasedBook.BookTitleSnapshot
                    : order.Book.Title,

                order.Book.CoverUrl,

                order.Subtotal,

                order.DiscountAmount,

                order.Amount,

                order.Currency,

                order.PaymentMethod,

                order.PromoCode != null
                    ? order.PromoCode.Code
                    : null,

                order.IsGift ? "gift" : "buy",

                order.IsGift && order.Gift != null
                    ? order.Gift.RecipientMobile
                    : null,

                order.PaidAt ?? order.CreatedAt,

                order.PurchasedBook != null
                    ? order.PurchasedBook.ExpiresAt
                    : (DateTime?)null
            ))
            .ToListAsync(cancellationToken);

        // Return history

        return new PurchaseHistoryDto(
            total,
            page,
            pageSize,
            (int)Math.Ceiling((double)total / pageSize),
            purchases
        );
    }

    public Task<List<MyBookDto>> GetMyBooksAsync(int uid) =>
        _db.PurchasedBooks.AsNoTracking()
            .Where(x => x.OwnerUserId == uid && x.Status != PurchasedBookStatus.Refunded)
            .OrderByDescending(x => x.Id)
            .Select(x => new MyBookDto(
                x.Id,
                x.BookTitleSnapshot,
                x.Status,
                x.PurchasedAt,
                x.ExpiresAt,
                x.Gift == null ? null : x.Gift.Sender.FullName,
                x.Vouchers.Select(v => new MyCouponDto(
                    v.Id, v.Code, v.TitleSnapshot, v.Voucher.Provider.Name,
                    v.UsesRemaining, v.UsageLimitSnapshot, v.Status, v.ExpiresAt)).ToList()))
            .ToListAsync();

    public Task<PaymentRef?> GetOwnPaymentAsync(int uid, int pid) =>
        _db.Payments.AsNoTracking()
            .Where(x => x.Id == pid && x.Order.BuyerUserId == uid)
            .Select(x => new PaymentRef(x.GatewayReference ?? "", x.Amount))
            .FirstOrDefaultAsync();

    private async Task SendProviderQuotaNotificationsAsync(
    int bookId,
    int sold,
    CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var quotas = await _db.Vouchers
            .AsNoTracking()
            .Where(v => v.BookId == bookId)
            .GroupBy(v => v.ProviderId)
            .Select(g => new
            {
                ProviderId = g.Key,
                Quota = g.Min(v => v.ProviderQuota)
            })
            .Where(x => x.Quota > 0)
            .ToListAsync(cancellationToken);

        if (quotas.Count == 0)
        {
            return;
        }

        var bookTitle = await _db.Books
            .AsNoTracking()
            .Where(b => b.Id == bookId)
            .Select(b => b.Title)
            .FirstOrDefaultAsync(cancellationToken);

        if (bookTitle is null)
        {
            return;
        }

        foreach (var item in quotas)
        {
            var percentage = (decimal)sold / item.Quota * 100m;

            if (percentage < 80m)
            {
                continue;
            }

            var threshold = percentage >= 100m ? 100 : 80;

            var notificationType = $"provider_quota_{threshold}";

            var providerUser = await _db.ProviderUsers
                .AsNoTracking()
                .Where(pu =>
                    pu.ProviderId == item.ProviderId &&
                    pu.Status == AccountStatus.Active &&
                    pu.Provider.Status == AccountStatus.Active &&
                    pu.User.Status == UserStatus.Active)
                .Select(pu => new
                {
                    pu.Id,
                    pu.UserId
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (providerUser is null)
            {
                continue;
            }

            var dataJson =
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    bookId,
                    providerId = item.ProviderId,
                    threshold
                });

            var alreadySent = await _db.Notifications
                .AnyAsync(n =>
                    n.ProviderUserId == providerUser.Id &&
                    n.Type == notificationType &&
                    n.DataJson == dataJson,
                    cancellationToken);

            if (alreadySent)
            {
                continue;
            }

            var title = threshold == 100
                ? "نفاد الحصة"
                : "اقتراب نفاد الحصة";

            var body = threshold == 100
                ? $"تم استهلاك كامل حصتك في دفتر {bookTitle}."
                : $"وصل استهلاك حصتك في دفتر {bookTitle} إلى 80% أو أكثر.";

            _db.Notifications.Add(new Notification
            {
                UserId = providerUser.UserId,
                ProviderUserId = providerUser.Id,
                Type = notificationType,
                Title = title,
                Body = body,
                DataJson = dataJson,
                Channel = "in_app",
                Status = MessageDeliveryStatus.Sent,
                IsRead = false,
                CreatedAt = now,
                SentAt = now
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}