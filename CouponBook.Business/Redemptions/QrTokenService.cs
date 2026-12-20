using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CouponBook.Business.Auth;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CouponBook.Business.Redemptions;

public record QrTokenPayload(int CustomerVoucherId, int OwnerUserId, long ExpUnix);

public record GeneratedQrTokenResult(
    int CustomerVoucherId,
    string QrToken,
    string ManualCode,
    DateTime ExpiresAtUtc);

public interface IQrTokenService
{
    Task<ServiceResult<GeneratedQrTokenResult>> GenerateAsync(
        int customerVoucherId,
        int currentUserId,
        CancellationToken ct = default);

    ServiceResult<QrTokenPayload> ValidateAndDecode(string qrToken, DateTime? nowUtc = null);
}

public class QrTokenService : IQrTokenService
{
    private const string InvalidOrOldQrMessage = "Invalid or old QR code";
    private readonly AppDbContext _db;
    private readonly byte[] _signingKey;

    public QrTokenService(AppDbContext db, IConfiguration? config = null)
    {
        _db = db;
        var secret = config?["QrToken:SecretKey"] ?? "ChangeThisToAStrongSecretKeyAtLeast32Chars!";
        _signingKey = Encoding.UTF8.GetBytes(secret);
    }

    public async Task<ServiceResult<GeneratedQrTokenResult>> GenerateAsync(
        int customerVoucherId,
        int currentUserId,
        CancellationToken ct = default)
    {
        var nowUtc = DateTime.UtcNow;

        var cv = await _db.CustomerVouchers
            .AsNoTracking()
            .Include(x => x.PurchasedBook)
            .FirstOrDefaultAsync(x => x.Id == customerVoucherId, ct);

        if (cv is null || cv.PurchasedBook is null || cv.PurchasedBook.OwnerUserId != currentUserId)
            return ServiceResult<GeneratedQrTokenResult>.Fail("voucher_not_found");

        if (cv.PurchasedBook.Status != PurchasedBookStatus.Active ||
            cv.PurchasedBook.ExpiresAt <= nowUtc ||
            cv.ExpiresAt <= nowUtc)
        {
            return ServiceResult<GeneratedQrTokenResult>.Fail("expired");
        }

        if (cv.UsesRemaining <= 0 || cv.Status == CustomerVoucherStatus.Used)
            return ServiceResult<GeneratedQrTokenResult>.Fail("no_uses_left");

        var expiresAt = nowUtc.AddSeconds(60);
        var expUnix = new DateTimeOffset(DateTime.SpecifyKind(expiresAt, DateTimeKind.Utc)).ToUnixTimeSeconds();
        var payload = new QrTokenPayload(cv.Id, currentUserId, expUnix);

        var payloadBytes = JsonSerializer.SerializeToUtf8Bytes(payload);
        var payloadB64 = Base64UrlEncode(payloadBytes);

        using var hmac = new HMACSHA256(_signingKey);
        var sigBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(payloadB64));
        var sigB64 = Base64UrlEncode(sigBytes);

        return ServiceResult<GeneratedQrTokenResult>.Ok(
            new GeneratedQrTokenResult(cv.Id, $"{payloadB64}.{sigB64}", cv.Code, expiresAt));
    }

    public ServiceResult<QrTokenPayload> ValidateAndDecode(string qrToken, DateTime? nowUtc = null)
    {
        if (string.IsNullOrWhiteSpace(qrToken))
            return ServiceResult<QrTokenPayload>.Fail(InvalidOrOldQrMessage);

        var parts = qrToken.Trim().Split('.');
        if (parts.Length != 2)
            return ServiceResult<QrTokenPayload>.Fail(InvalidOrOldQrMessage);

        try
        {
            var payloadBytes = Base64UrlDecode(parts[0]);
            var sigBytes = Base64UrlDecode(parts[1]);

            using var hmac = new HMACSHA256(_signingKey);
            var expectedSig = hmac.ComputeHash(Encoding.UTF8.GetBytes(parts[0]));

            if (!CryptographicOperations.FixedTimeEquals(sigBytes, expectedSig))
                return ServiceResult<QrTokenPayload>.Fail(InvalidOrOldQrMessage);

            var currentUtc = nowUtc ?? DateTime.UtcNow;
            var nowUnix = new DateTimeOffset(DateTime.SpecifyKind(currentUtc, DateTimeKind.Utc)).ToUnixTimeSeconds();
            var parsed = JsonSerializer.Deserialize<QrTokenPayload>(payloadBytes);

            if (parsed is null || parsed.ExpUnix <= nowUnix)
                return ServiceResult<QrTokenPayload>.Fail(InvalidOrOldQrMessage);

            return ServiceResult<QrTokenPayload>.Ok(parsed);
        }
        catch
        {
            return ServiceResult<QrTokenPayload>.Fail(InvalidOrOldQrMessage);
        }
    }

    private static string Base64UrlEncode(byte[] input) =>
        Convert.ToBase64String(input).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string input)
    {
        var s = input.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }
        return Convert.FromBase64String(s);
    }
}