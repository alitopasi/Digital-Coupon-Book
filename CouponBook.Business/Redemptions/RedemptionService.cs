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
    string CustomerFirstName);

public record RedemptionResult(
    int RedemptionId,
    int UsesRemaining,
    CustomerVoucherStatus Status,
    DateTime RedeemedAt);

public interface IRedemptionService
{
    Task<ServiceResult<ScanResult>> ValidateAsync(int userId, string code);
    Task<ServiceResult<RedemptionResult>> ConfirmAsync(int userId, string code, decimal? billAmount);
}

public class RedemptionService : IRedemptionService
{
    private readonly AppDbContext _db;

    public RedemptionService(AppDbContext db) => _db = db;

    private async Task<ServiceResult<ProviderUser>> GetActiveProviderUserAsync(int uid)
    {
        var pu = await _db.ProviderUsers
            .Include(x => x.Provider)
            .FirstOrDefaultAsync(x => x.UserId == uid && x.Status == AccountStatus.Active);

        if (pu is null || pu.Provider is null)
            return ServiceResult<ProviderUser>.Fail("provider_access_denied");

        if (pu.Provider.Status == AccountStatus.Suspended)
            return ServiceResult<ProviderUser>.Fail("provider_suspended");

        if (pu.Provider.Status != AccountStatus.Active)
            return ServiceResult<ProviderUser>.Fail("provider_inactive");

        return ServiceResult<ProviderUser>.Ok(pu);
    }

    private static string? Invalid(ProviderUser pu, CustomerVoucher cv)
    {
        if (cv.Voucher.ProviderId != pu.ProviderId)
            return "wrong_provider";

        if (cv.PurchasedBook.Status != PurchasedBookStatus.Active || cv.ExpiresAt <= DateTime.UtcNow)
            return "expired";

        if (cv.UsesRemaining <= 0 || cv.Status == CustomerVoucherStatus.Used)
            return "no_uses_left";

        return null;
    }

    public async Task<ServiceResult<ScanResult>> ValidateAsync(int uid, string code)
    {
        var providerCheck = await GetActiveProviderUserAsync(uid);
        if (!providerCheck.Succeeded || providerCheck.Value is null)
            return ServiceResult<ScanResult>.Fail(providerCheck.ErrorCode ?? "provider_access_denied");

        var pu = providerCheck.Value;

        var cv = await _db.CustomerVouchers
            .AsNoTracking()
            .Include(x => x.Voucher)
            .Include(x => x.PurchasedBook)
                .ThenInclude(x => x.Owner)
            .FirstOrDefaultAsync(x => x.Code == code);

        if (cv is null)
            return ServiceResult<ScanResult>.Fail("invalid_code");

        var err = Invalid(pu, cv);
        if (err is not null)
            return ServiceResult<ScanResult>.Fail(err);

        var first = (cv.PurchasedBook.Owner?.FullName ?? "")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault() ?? "";

        return ServiceResult<ScanResult>.Ok(
            new ScanResult(cv.Id, cv.TitleSnapshot, cv.TermsSnapshot, cv.UsesRemaining, first));
    }

    public async Task<ServiceResult<RedemptionResult>> ConfirmAsync(int uid, string code, decimal? bill)
    {
        var providerCheck = await GetActiveProviderUserAsync(uid);
        if (!providerCheck.Succeeded || providerCheck.Value is null)
            return ServiceResult<RedemptionResult>.Fail(providerCheck.ErrorCode ?? "provider_access_denied");

        var pu = providerCheck.Value;

        await using var tx = await _db.Database.BeginTransactionAsync();

        var rows = await _db.CustomerVouchers
            .FromSqlInterpolated($"SELECT * FROM \"CustomerVouchers\" WHERE \"Code\" = {code} FOR UPDATE")
            .ToListAsync();

        var cv = rows.FirstOrDefault();
        if (cv is null)
            return ServiceResult<RedemptionResult>.Fail("invalid_code");

        await _db.Entry(cv).Reference(x => x.Voucher).LoadAsync();
        await _db.Entry(cv).Reference(x => x.PurchasedBook).LoadAsync();

        var err = Invalid(pu, cv);
        if (err is not null)
            return ServiceResult<RedemptionResult>.Fail(err);

        cv.UsesRemaining--;

        cv.Status = cv.UsesRemaining == 0
            ? CustomerVoucherStatus.Used
            : cv.UsesRemaining < cv.UsageLimitSnapshot
                ? CustomerVoucherStatus.PartlyUsed
                : CustomerVoucherStatus.Available;

        var r = new Redemption
        {
            CustomerVoucherId = cv.Id,
            ProviderId = pu.ProviderId,
            ProviderUserId = pu.Id,
            FaceValueSnapshot = cv.FaceValueSnapshot,
            BillAmount = bill,
            Status = RedemptionStatus.Used
        };

        _db.Redemptions.Add(r);

        if (cv.PurchasedBook.OwnerUserId.HasValue)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = cv.PurchasedBook.OwnerUserId.Value,
                Type = "voucher_used",
                Title = "Voucher used",
                Body = $"{cv.TitleSnapshot} was redeemed."
            });
        }

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return ServiceResult<RedemptionResult>.Ok(
            new RedemptionResult(r.Id, cv.UsesRemaining, cv.Status, r.RedeemedAt));
    }
}