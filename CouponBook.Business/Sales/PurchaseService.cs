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
    Task<List<MyBookDto>> GetMyBooksAsync(int userId);
    Task<PaymentRef?> GetOwnPaymentAsync(int userId, int paymentId);
    Task<ServiceResult<PromoCodePreviewDto>> ValidatePromoCodeAsync(
    int userId,
    int bookId,
    string promoCode,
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
                     b.Status == BookStatus.Published &&
                     b.SaleStartAt <= now &&
                     b.SaleEndAt >= now,
                cancellationToken);

        if (book == null || book.Vouchers.Count == 0)
        {
            return ServiceResult<PromoCodePreviewDto>
                .Fail("book_unavailable");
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

        // Validate gift information
        string? recipientMobile = null;

        if (request.IsGift)
        {
            if (string.IsNullOrWhiteSpace(
                request.RecipientMobile))
            {
                return ServiceResult<PurchaseStarted>
                    .Fail("gift_mobile_required");
            }

            recipientMobile = AccountService.NormalizeMobile(
                request.RecipientMobile);
        }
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

        Audit(order.BuyerUserId, "PAYMENT_WEBHOOK", "Order", order.Id.ToString(), "SUCCESS", null, ip);
        await _db.SaveChangesAsync();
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

        var purchasedBook = await _db.PurchasedBooks
            .Include(x => x.Vouchers)
            .FirstOrDefaultAsync(x => x.OrderId == payment.OrderId);

        if (purchasedBook is not null && purchasedBook.Vouchers.Any(v => v.UsesRemaining < v.UsageLimitSnapshot))
        {
            return ServiceResult<string>.Fail("voucher_already_redeemed");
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

        Audit(adminUserId, "PAYMENT_REFUND", "Payment", payment.Id.ToString(), "REFUNDED", cleanReason, ip);
        await _db.SaveChangesAsync();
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

            var senderName = await _db.Users
                .Where(x => x.Id == order.Gift.SenderUserId)
                .Select(x => x.FullName)
                .FirstOrDefaultAsync() ?? "A friend";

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

            Audit(
                order.BuyerUserId,
                "GIFT_DISPATCH",
                "Gift",
                order.Gift.Id.ToString(),
                recipient is not null ? "CLAIMED_ON_ACTIVATION" : "PENDING_CLAIM",
                $"to={normalizedRecipientMobile};from={senderName};msg={order.Gift.Message}");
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

    private void Audit(
        int? uid,
        string action,
        string type,
        string id,
        string result,
        string? reason = null,
        string? ip = null) =>
        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorType = uid.HasValue ? ActorType.Admin : ActorType.System,
            ActorId = uid,
            Action = action,
            EntityType = type,
            EntityId = id,
            Result = result,
            Reason = reason,
            Ip = ip
        });

    public Task<OrderDto?> GetOrderAsync(int uid, int oid) =>
        _db.Orders.AsNoTracking()
            .Where(x => x.Id == oid && x.BuyerUserId == uid)
            .Select(x => new OrderDto(
                x.Id, x.BookId, x.Subtotal, x.DiscountAmount, x.Amount,
                x.Currency, x.Status, x.IsGift, x.CreatedAt, x.PaidAt))
            .FirstOrDefaultAsync();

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
}