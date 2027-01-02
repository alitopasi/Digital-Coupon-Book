using CouponBook.Business.Auth;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Business.Redemptions;

public record ScanResult(
    int CustomerVoucherId,
    string VoucherTitle,
    string Terms,
    int UsesRemaining,
    int UsageLimitSnapshot,
    string CustomerFirstName);

public record NoUsesLeftResult(
    string Message,
    DateTime? LastRedeemedAt);

public record RedemptionResult(
    int RedemptionId,
    int UsesRemaining,
    CustomerVoucherStatus Status,
    DateTime RedeemedAt);

public record GeneratedQrResult(
    int CustomerVoucherId,
    string QrToken,
    string ManualCode,
    DateTime ExpiresAtUtc);

public interface IRedemptionService
{
    Task<ServiceResult<ScanResult>> ValidateAsync(int userId, string code, CancellationToken ct = default);
    Task<ServiceResult<ScanResult>> ValidateWithQrAsync(int userId, string? code, string? qrToken, CancellationToken ct = default);
    Task<ServiceResult<NoUsesLeftResult>> GetLastRedemptionInfoAsync(int customerVoucherId, CancellationToken ct = default);
    Task<ServiceResult<RedemptionResult>> ConfirmAsync(int userId, string code, decimal? billAmount, CancellationToken ct = default);
    Task<ServiceResult<RedemptionResult>> ConfirmWithQrAsync(int userId, string? code, string? qrToken, decimal? billAmount, CancellationToken ct = default);
    Task<ServiceResult<GeneratedQrResult>> GenerateQrAsync(int customerVoucherId, int currentUserId, CancellationToken ct = default);
}

public class RedemptionService : IRedemptionService
{
    private const string InvalidOrOldQrMessage = "Invalid or old QR code";
    private const string InvalidCodeMessage = "Invalid code";
    private const string WrongProviderMessage = "Belongs to another provider";
    private const string BookExpiredMessage = "Book expired";
    private const string NoUsesLeftMessage = "No uses left";

    private readonly AppDbContext _db;
    private readonly IQrTokenService _qrTokenService;

    public RedemptionService(AppDbContext db, IQrTokenService qrTokenService)
    {
        _db = db;
        _qrTokenService = qrTokenService;
    }

    private async Task<ServiceResult<ProviderUser>> GetActiveProviderUserAsync(int uid, CancellationToken ct)
    {
        var pu = await _db.ProviderUsers
            .Include(x => x.Provider)
            .FirstOrDefaultAsync(x => x.UserId == uid && x.Status == AccountStatus.Active, ct);

        if (pu is null || pu.Provider is null || pu.Provider.Status != AccountStatus.Active)
            return ServiceResult<ProviderUser>.Fail("provider_inactive_or_unauthorized");

        return ServiceResult<ProviderUser>.Ok(pu);
    }

    public async Task<ServiceResult<NoUsesLeftResult>> GetLastRedemptionInfoAsync(
        int customerVoucherId,
        CancellationToken ct = default)
    {
        var lastRedeemedAt = await _db.Redemptions
    .AsNoTracking()
    .Where(r =>
        r.CustomerVoucherId == customerVoucherId &&
        r.Status == RedemptionStatus.Used)
    .OrderByDescending(r => r.RedeemedAt)
    .Select(r => (DateTime?)r.RedeemedAt)
    .FirstOrDefaultAsync(ct);

        return ServiceResult<NoUsesLeftResult>.Ok(new NoUsesLeftResult(NoUsesLeftMessage, lastRedeemedAt));
    }

    private async Task<ServiceResult<ScanResult>> EvaluateScanAsync(
        ProviderUser pu,
        CustomerVoucher cv,
        DateTime nowUtc,
        CancellationToken ct)
    {
        if (cv.Voucher is null || cv.Voucher.ProviderId != pu.ProviderId)
            return ServiceResult<ScanResult>.Fail(WrongProviderMessage);

        if (cv.PurchasedBook is null ||
            cv.PurchasedBook.Status != PurchasedBookStatus.Active ||
            cv.PurchasedBook.ExpiresAt <= nowUtc ||
            cv.ExpiresAt <= nowUtc)
        {
            return ServiceResult<ScanResult>.Fail(BookExpiredMessage);
        }

        if (cv.UsesRemaining <= 0 || cv.Status == CustomerVoucherStatus.Used)
        {
            var lastRedeemedAt = await _db.Redemptions
                .AsNoTracking()
                .Where(r => r.CustomerVoucherId == cv.Id)
                .OrderByDescending(r => r.RedeemedAt)
                .Select(r => (DateTime?)r.RedeemedAt)
                .FirstOrDefaultAsync(ct);

            var formattedError = lastRedeemedAt.HasValue
                ? $"{NoUsesLeftMessage} | LastRedeemedAt: {lastRedeemedAt.Value:O}"
                : NoUsesLeftMessage;

            return ServiceResult<ScanResult>.Fail(formattedError);
        }

        var fullName = cv.PurchasedBook.Owner?.FullName?.Trim() ?? string.Empty;
        var firstName = fullName
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault() ?? string.Empty;

        return ServiceResult<ScanResult>.Ok(new ScanResult(
            cv.Id,
            cv.TitleSnapshot,
            cv.TermsSnapshot,
            cv.UsesRemaining,
            cv.UsageLimitSnapshot,
            firstName));
    }

    public Task<ServiceResult<ScanResult>> ValidateAsync(int uid, string code, CancellationToken ct = default)
        => ValidateWithQrAsync(uid, code, null, ct);

    public async Task<ServiceResult<ScanResult>> ValidateWithQrAsync(
        int uid,
        string? code,
        string? qrToken,
        CancellationToken ct = default)
    {
        var nowUtc = DateTime.UtcNow;

        var resolveResult = await ResolveCustomerVoucherForScanAsync(code, qrToken, asNoTracking: true, ct);
        if (!resolveResult.Succeeded || resolveResult.Value is null)
            return ServiceResult<ScanResult>.Fail(resolveResult.ErrorCode ?? InvalidCodeMessage);

        var providerCheck = await GetActiveProviderUserAsync(uid, ct);
        if (!providerCheck.Succeeded || providerCheck.Value is null)
            return ServiceResult<ScanResult>.Fail(providerCheck.ErrorCode ?? "provider_inactive_or_unauthorized");

        return await EvaluateScanAsync(providerCheck.Value, resolveResult.Value, nowUtc, ct);
    }

    public Task<ServiceResult<RedemptionResult>> ConfirmAsync(
        int uid,
        string code,
        decimal? bill,
        CancellationToken ct = default)
        => ConfirmWithQrAsync(uid, code, null, bill, ct);

    public async Task<ServiceResult<RedemptionResult>> ConfirmWithQrAsync(
        int uid,
        string? code,
        string? qrToken,
        decimal? bill,
        CancellationToken ct = default)
    {
        if (bill is < 0)
            return ServiceResult<RedemptionResult>.Fail("invalid_bill_amount");

        var nowUtc = DateTime.UtcNow;

        var resolveResult = await ResolveCustomerVoucherForScanAsync(code, qrToken, asNoTracking: true, ct);
        if (!resolveResult.Succeeded || resolveResult.Value is null)
            return ServiceResult<RedemptionResult>.Fail(resolveResult.ErrorCode ?? InvalidCodeMessage);

        var providerCheck = await GetActiveProviderUserAsync(uid, ct);
        if (!providerCheck.Succeeded || providerCheck.Value is null)
            return ServiceResult<RedemptionResult>.Fail(providerCheck.ErrorCode ?? "provider_inactive_or_unauthorized");

        var pu = providerCheck.Value;
        var cvSnapshot = resolveResult.Value;

        var scanCheck = await EvaluateScanAsync(pu, cvSnapshot, nowUtc, ct);
        if (!scanCheck.Succeeded)
            return ServiceResult<RedemptionResult>.Fail(scanCheck.ErrorCode ?? InvalidCodeMessage);

        var usedStatus = CustomerVoucherStatus.Used.ToString();
        var partlyUsedStatus = CustomerVoucherStatus.PartlyUsed.ToString();
        var availableStatus = CustomerVoucherStatus.Available.ToString();

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        // Lock and verify scanner assignment

        var scannerAssignments = await _db.ProviderUsers
            .FromSqlInterpolated(
                $"SELECT * FROM \"ProviderUsers\" WHERE \"Id\" = {pu.Id} FOR SHARE")
            .AsNoTracking()
            .ToListAsync(ct);

        var scannerAssignment =
            scannerAssignments.SingleOrDefault();

        if (scannerAssignment == null ||
            scannerAssignment.UserId != uid ||
            scannerAssignment.ProviderId != pu.ProviderId ||
            scannerAssignment.Status != AccountStatus.Active)
        {
            return ServiceResult<RedemptionResult>
                .Fail("provider_account_changed");
        }

        // Get scanner information

        var scanner = await _db.Users
            .AsNoTracking()
            .Where(user =>
                user.Id == uid &&
                user.Status == UserStatus.Active)
            .Select(user => new
            {
                user.Id,
                user.FullName
            })
            .SingleOrDefaultAsync(ct);

        if (scanner == null)
        {
            return ServiceResult<RedemptionResult>
                .Fail("scanner_account_inactive");
        }

        // تحديث ذري في PostgreSQL لمنع الاسترداد المزدوج عند التزامن
        var rowsAffected = await _db.Database.ExecuteSqlInterpolatedAsync($@"
            UPDATE ""CustomerVouchers""
            SET ""UsesRemaining"" = ""UsesRemaining"" - 1,
                ""Status"" = CASE
                    WHEN ""UsesRemaining"" - 1 = 0 THEN {usedStatus}
                    WHEN ""UsesRemaining"" - 1 < ""UsageLimitSnapshot"" THEN {partlyUsedStatus}
                    ELSE {availableStatus}
                END
            WHERE ""Id"" = {cvSnapshot.Id}
              AND ""UsesRemaining"" > 0
              AND ""ExpiresAt"" > {nowUtc};", ct);

        if (rowsAffected == 0)
        {
            await tx.RollbackAsync(ct);
            return ServiceResult<RedemptionResult>.Fail(NoUsesLeftMessage);
        }

        var updatedVoucher = await _db.CustomerVouchers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == cvSnapshot.Id, ct);

        var newUsesRemaining = updatedVoucher?.UsesRemaining ?? Math.Max(0, cvSnapshot.UsesRemaining - 1);
        var newStatus = updatedVoucher?.Status ?? (newUsesRemaining == 0
            ? CustomerVoucherStatus.Used
            : newUsesRemaining < cvSnapshot.UsageLimitSnapshot
                ? CustomerVoucherStatus.PartlyUsed
                : CustomerVoucherStatus.Available);

        var redeemedAt = DateTime.UtcNow;

        var r = new Redemption
        {
            CustomerVoucherId = cvSnapshot.Id,

            ProviderId = pu.ProviderId,

            ProviderUserId = pu.Id,

            // Scanner information snapshot

            ScannerUserIdSnapshot = scanner.Id,

            ScannerNameSnapshot = scanner.FullName,

            FaceValueSnapshot = cvSnapshot.FaceValueSnapshot,

            BillAmount = bill,

            Status = RedemptionStatus.Used,

            RedeemedAt = redeemedAt
        };

        _db.Redemptions.Add(r);

        if (cvSnapshot.PurchasedBook?.OwnerUserId.HasValue == true)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = cvSnapshot.PurchasedBook.OwnerUserId.Value,
                Type = "voucher_used",
                Title = "Voucher used",
                Body = $"{cvSnapshot.TitleSnapshot} was redeemed."
            });
        }

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return ServiceResult<RedemptionResult>.Ok(
            new RedemptionResult(r.Id, newUsesRemaining, newStatus, redeemedAt));
    }

    public async Task<ServiceResult<GeneratedQrResult>> GenerateQrAsync(
        int customerVoucherId,
        int currentUserId,
        CancellationToken ct = default)
    {
        var qrResult = await _qrTokenService.GenerateAsync(customerVoucherId, currentUserId, ct);
        if (!qrResult.Succeeded || qrResult.Value is null)
            return ServiceResult<GeneratedQrResult>.Fail(qrResult.ErrorCode ?? InvalidOrOldQrMessage);

        var v = qrResult.Value;
        return ServiceResult<GeneratedQrResult>.Ok(
            new GeneratedQrResult(v.CustomerVoucherId, v.QrToken, v.ManualCode, v.ExpiresAtUtc));
    }

    private async Task<ServiceResult<CustomerVoucher>> ResolveCustomerVoucherForScanAsync(
        string? code,
        string? qrToken,
        bool asNoTracking,
        CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(qrToken))
        {
            var qrCheck = _qrTokenService.ValidateAndDecode(qrToken);
            if (!qrCheck.Succeeded || qrCheck.Value is null)
                return ServiceResult<CustomerVoucher>.Fail(InvalidOrOldQrMessage);

            var payload = qrCheck.Value;

            var qrQuery = _db.CustomerVouchers
                .Include(x => x.Voucher)
                .Include(x => x.PurchasedBook)
                    .ThenInclude(x => x.Owner)
                .AsQueryable();

            if (asNoTracking)
                qrQuery = qrQuery.AsNoTracking();

            var cvByQr = await qrQuery.FirstOrDefaultAsync(x => x.Id == payload.CustomerVoucherId, ct);
            if (cvByQr is null || cvByQr.PurchasedBook?.OwnerUserId != payload.OwnerUserId)
                return ServiceResult<CustomerVoucher>.Fail(InvalidOrOldQrMessage);

            return ServiceResult<CustomerVoucher>.Ok(cvByQr);
        }

        var normalizedCode = code?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedCode))
            return ServiceResult<CustomerVoucher>.Fail(InvalidCodeMessage);

        var codeQuery = _db.CustomerVouchers
            .Include(x => x.Voucher)
            .Include(x => x.PurchasedBook)
                .ThenInclude(x => x.Owner)
            .AsQueryable();

        if (asNoTracking)
            codeQuery = codeQuery.AsNoTracking();

        var cv = await codeQuery.FirstOrDefaultAsync(x => x.Code == normalizedCode, ct);
        if (cv is null)
            return ServiceResult<CustomerVoucher>.Fail(InvalidCodeMessage);

        return ServiceResult<CustomerVoucher>.Ok(cv);
    }
}