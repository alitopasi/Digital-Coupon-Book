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

    public async Task<ServiceResult<PurchaseStarted>> StartPurchaseAsync(
        int userId,
        int bookId,
        PurchaseRequestData? request = null)
    {
        request ??= new PurchaseRequestData(null, false, null, null, "card");
        var now = DateTime.UtcNow;

        var book = await _db.Books
            .Include(x => x.Vouchers)
            .FirstOrDefaultAsync(b => b.Id == bookId &&
                                     b.Status == BookStatus.Published &&
                                     b.SaleStartAt <= now &&
                                     b.SaleEndAt >= now);

        if (book is null || book.Vouchers.Count == 0)
            return ServiceResult<PurchaseStarted>.Fail("book_unavailable");

        var sold = await _db.PurchasedBooks
            .CountAsync(x => x.BookId == bookId && x.Status != PurchasedBookStatus.Refunded);

        if (book.Vouchers.Any(v => sold >= v.ProviderQuota))
            return ServiceResult<PurchaseStarted>.Fail("sold_out");

        string? recipientMobile = null;
        if (request.IsGift)
        {
            if (string.IsNullOrWhiteSpace(request.RecipientMobile))
                return ServiceResult<PurchaseStarted>.Fail("gift_mobile_required");

            recipientMobile = AccountService.NormalizeMobile(request.RecipientMobile);
        }

        decimal discount = 0;
        PromoCode? promo = null;

        if (!string.IsNullOrWhiteSpace(request.PromoCode))
        {
            var normalizedCode = request.PromoCode.Trim().ToUpperInvariant();

            promo = await _db.PromoCodes
                .Include(x => x.Books)
                .FirstOrDefaultAsync(x => x.Code.ToUpper() == normalizedCode && x.IsActive);

            if (promo is null ||
                promo.DiscountValue <= 0 ||
                promo.ValidFrom > now ||
                promo.ValidTo < now ||
                (promo.Books.Count > 0 && !promo.Books.Any(x => x.BookId == bookId)))
            {
                return ServiceResult<PurchaseStarted>.Fail("invalid_promo");
            }

            var totalUsed = await _db.Orders.CountAsync(x => x.PromoCodeId == promo.Id && x.Status == OrderStatus.Paid);
            var mineUsed = await _db.Orders.CountAsync(x => x.PromoCodeId == promo.Id &&
                                                            x.BuyerUserId == userId &&
                                                            x.Status == OrderStatus.Paid);

            if (totalUsed >= promo.TotalUsageLimit || mineUsed >= promo.PerCustomerLimit)
                return ServiceResult<PurchaseStarted>.Fail("promo_used_up");

            discount = promo.DiscountType == PromoDiscountType.Percentage
                ? Math.Round(book.Price * (promo.DiscountValue / 100m), 3)
                : promo.DiscountValue;

            if (book.Price - discount <= 0)
                return ServiceResult<PurchaseStarted>.Fail("promo_zero_price");
        }

        var method = string.IsNullOrWhiteSpace(request.PaymentMethod)
            ? "card"
            : request.PaymentMethod.Trim().ToLowerInvariant();

        await using var tx = await _db.Database.BeginTransactionAsync();

        var order = new Order
        {
            BuyerUserId = userId,
            BookId = bookId,
            PromoCodeId = promo?.Id,
            Subtotal = book.Price,
            DiscountAmount = discount,
            Amount = book.Price - discount,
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