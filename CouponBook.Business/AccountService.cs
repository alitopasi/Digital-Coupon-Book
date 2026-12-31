using System.Security.Cryptography;
using System.Text;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Business.Auth;

public record UserProfile(
    int Id,
    string FullName,
    string Mobile,
    string? Email,
    string Language,
    bool IsCustomer,
    bool IsProvider,
    bool IsAdmin);

public record OtpRequested(string Status);

public record SavingsSummary(
    decimal TotalSaved,
    int RedemptionsCount,
    string Currency,
    string DisplayText);

public class LoginResult
{
    public string AccessToken { get; set; } = "";
    public string TokenType { get; set; } = "Bearer";
    public int ExpiresIn { get; set; }
    public UserProfile User { get; set; } = null!;
}

public interface IAccountService
{
    Task<ServiceResult<OtpRequested>> RequestOtpAsync(string mobile);
    Task<ServiceResult<LoginResult>> VerifyOtpAsync(string mobile, string code, string? fullName = null);
    Task<ServiceResult<LoginResult>> AdminLoginAsync(string email, string password);
    Task<ServiceResult<UserProfile>> GetProfileAsync(int userId);
    Task<ServiceResult<UserProfile>> UpdateProfileAsync(int userId, string fullName, string? email, string language);
    Task<ServiceResult<SavingsSummary>> GetSavingsAsync(int userId);
}

public class AccountService : IAccountService
{
    private readonly UserManager<User> _users;
    private readonly ITokenService _tokens;
    private readonly AppDbContext _db;
    private readonly IWhatsAppSender _whatsappSender;

    public AccountService(
        UserManager<User> users,
        ITokenService tokens,
        AppDbContext db,
        IWhatsAppSender whatsappSender)
    {
        _users = users;
        _tokens = tokens;
        _db = db;
        _whatsappSender = whatsappSender;
    }

    public async Task<ServiceResult<OtpRequested>> RequestOtpAsync(string mobile)
    {
        mobile = NormalizeMobile(mobile);

        

        var recent = await _db.OtpCodes.CountAsync(
            x => x.MobileNumber == mobile && x.CreatedAt > DateTime.UtcNow.AddMinutes(-10));

        if (recent >= 5)
            return ServiceResult<OtpRequested>.Fail("otp_rate_limited");

        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

        _db.OtpCodes.Add(new OtpCode
        {
            MobileNumber = mobile,
            CodeHash = Hash(code),
            ExpiresAt = DateTime.UtcNow.AddMinutes(5)
        });

            var sendResult = await _whatsappSender.SendOtpAsync(mobile, code);

        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorType = ActorType.System,
            Action = "WHATSAPP_OTP",
            EntityType = "OtpCode",
            EntityId = mobile,
            Result = sendResult.Sent ? "SENT" : "FAILED",
            Reason = sendResult.Sent ? sendResult.ProviderMessageId : sendResult.ErrorMessage
        });

        await _db.SaveChangesAsync();

        if (!sendResult.Sent)
            return ServiceResult<OtpRequested>.Fail("whatsapp_send_failed");

        return ServiceResult<OtpRequested>.Ok(new("sent"));
    }

    public async Task<ServiceResult<LoginResult>> AdminLoginAsync(
    string email,
    string password)
    {
        // Normalize email
        var normalizedEmail = email.Trim().ToLowerInvariant();

        // Find admin in Admins table
        var admins = await _db.Admins
            .Where(a =>
                a.Email != null &&
                a.Email.ToLower() == normalizedEmail)
            .Take(2)
            .ToListAsync();

        var admin = admins.Count == 1
            ? admins[0]
            : null;

        // Check if admin exists
        if (admin == null)
        {
            return ServiceResult<LoginResult>
                .Fail("invalid_credentials");
        }

        // Check account status
        if (!admin.IsActive)
        {
            return ServiceResult<LoginResult>
                .Fail("account_disabled");
        }

        // Check first login activation
        if (!AdminActivation.IsComplete(admin))
        {
            return ServiceResult<LoginResult>
                .Fail("admin_first_login_required");
        }

        // Check password hash
        if (string.IsNullOrWhiteSpace(admin.PasswordHash))
        {
            return ServiceResult<LoginResult>
                .Fail("invalid_credentials");
        }

        // Verify password
        var passwordHasher = new PasswordHasher<Admin>();

        var verificationResult =
            passwordHasher.VerifyHashedPassword(
                admin,
                admin.PasswordHash,
                password);

        if (verificationResult ==
            PasswordVerificationResult.Failed)
        {
            return ServiceResult<LoginResult>
                .Fail("invalid_credentials");
        }

        // Update password hash if required
        if (verificationResult ==
            PasswordVerificationResult.SuccessRehashNeeded)
        {
            admin.PasswordHash =
                passwordHasher.HashPassword(
                    admin,
                    password);

            await _db.SaveChangesAsync();
        }

        // Generate Admin JWT
        var token = _tokens.CreateAdminAccessToken(admin);

        return ServiceResult<LoginResult>.Ok(
            new LoginResult
            {
                AccessToken = token.Value,

                TokenType = "Bearer",

                ExpiresIn = token.ExpiresInSeconds,

                User = new UserProfile(
                    admin.Id,
                    admin.Name,
                    admin.PhoneNumber ?? "",
                    admin.Email,
                    "ar",
                    false,
                    false,
                    true)
            });
    }

    private async Task ClaimPendingGifts(User u)
    {
        var normalizedUserMobile = NormalizeMobile(u.PhoneNumber ?? "");
        if (string.IsNullOrWhiteSpace(normalizedUserMobile))
            return;

        var gifts = await _db.Gifts
            .Include(x => x.Sender)
            .Include(x => x.Order)
                .ThenInclude(x => x.PurchasedBook)
            .Where(x => x.Status == GiftStatus.Sent &&
                        (x.RecipientMobile == normalizedUserMobile || x.RecipientMobile == u.PhoneNumber))
            .ToListAsync();

        var now = DateTime.UtcNow;
        foreach (var g in gifts)
        {
            g.RecipientMobile = normalizedUserMobile;
            g.RecipientUserId = u.Id;
            g.Status = GiftStatus.Claimed;
            g.ClaimedAt = now;

            if (g.Order.PurchasedBook is not null)
            {
                g.Order.PurchasedBook.OwnerUserId = u.Id;
            }

            _db.Notifications.Add(new Notification
            {
                UserId = u.Id,
                Type = "gift_received",
                Title = "Gift received",
                Body = $"You received '{g.Order.PurchasedBook?.BookTitleSnapshot ?? "a coupon book"}' from {g.Sender.FullName}."
            });

            _db.Notifications.Add(new Notification
            {
                UserId = g.SenderUserId,
                Type = "gift_claimed",
                Title = "Gift claimed",
                Body = $"{u.FullName} claimed your gift."
            });
        }
    }

    public async Task<ServiceResult<SavingsSummary>> GetSavingsAsync(int userId)
    {
        var exists = await _db.Users.AnyAsync(u => u.Id == userId);
        if (!exists)
            return ServiceResult<SavingsSummary>.Fail("not_found");

        var redemptions = await _db.Redemptions
            .AsNoTracking()
            .Where(r => r.Status == RedemptionStatus.Used &&
                        r.CustomerVoucher.PurchasedBook.OwnerUserId == userId)
            .Select(r => r.FaceValueSnapshot)
            .ToListAsync();

        var totalSaved = redemptions.Sum();
        var formatted = totalSaved.ToString("0.##");

        return ServiceResult<SavingsSummary>.Ok(new SavingsSummary(
            totalSaved,
            redemptions.Count,
            "JOD",
            $"You saved {formatted} JOD"));
    }

    public async Task<ServiceResult<UserProfile>> GetProfileAsync(int id)
    {
        var u = await _users.FindByIdAsync(id.ToString());
        if (u == null)
            return ServiceResult<UserProfile>.Fail("not_found");
        return ServiceResult<UserProfile>.Ok(Profile(u, await _db.ProviderUsers.AnyAsync(x => x.UserId == id && x.Status == AccountStatus.Active)));
    }

    public async Task<ServiceResult<UserProfile>> UpdateProfileAsync(int id, string name, string? email, string language)
    {
        var u = await _users.FindByIdAsync(id.ToString());
        if (u == null)
            return ServiceResult<UserProfile>.Fail("not_found");
        u.FullName = name;
        u.Email = email;
        u.Language = language;
        var r = await _users.UpdateAsync(u);
        if (!r.Succeeded)
            return ServiceResult<UserProfile>.Fail("update_failed", r.Errors.Select(x => x.Description));
        return ServiceResult<UserProfile>.Ok(Profile(u, await _db.ProviderUsers.AnyAsync(x => x.UserId == id && x.Status == AccountStatus.Active)));
    }

    private static UserProfile Profile(User u, bool p) =>
        new(
            u.Id,
            u.FullName,
            u.PhoneNumber ?? "",
            u.Email,
            u.Language,
            u.IsCustomer,
            p,
            u.IsAdmin
        );

    public static string NormalizeMobile(string x)
    {
        var cleaned = new string(x
            .Where(c => char.IsDigit(c) || c == '+')
            .ToArray())
            .Trim();
        if (cleaned.StartsWith("00"))
            cleaned = "+" + cleaned[2..];
        return cleaned;
    }

    private static string Hash(string x) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(x)));

    public async Task<ServiceResult<LoginResult>> VerifyOtpAsync(string mobile, string code, string? fullName = null)
    {
        mobile = NormalizeMobile(mobile);
        var cleanCode = code.Trim();

        

        var otp = await _db.OtpCodes
            .Where(x => x.MobileNumber == mobile && x.UsedAt == null)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync();

        if (otp is null)
            return ServiceResult<LoginResult>.Fail("invalid_otp");

        if (otp.ExpiresAt <= DateTime.UtcNow)
            return ServiceResult<LoginResult>.Fail("otp_expired");

        if (otp.Attempts >= 5)
            return ServiceResult<LoginResult>.Fail("otp_too_many_attempts");

        if (!string.Equals(otp.CodeHash, Hash(cleanCode), StringComparison.OrdinalIgnoreCase))
        {
            otp.Attempts++;
            await _db.SaveChangesAsync();
            return ServiceResult<LoginResult>.Fail("invalid_otp");
        }

        otp.UsedAt = DateTime.UtcNow;

        var user = await _db.Users.FirstOrDefaultAsync(x => x.PhoneNumber == mobile);

        if (user is null)
        {
            user = new User
            {
                UserName = mobile,
                PhoneNumber = mobile,
                PhoneNumberConfirmed = true,
                FullName = string.IsNullOrWhiteSpace(fullName) ? "" : fullName.Trim(),
                IsCustomer = true,
                Status = UserStatus.Active
            };

            var created = await _users.CreateAsync(user);
            if (!created.Succeeded)
            {
                return ServiceResult<LoginResult>.Fail(
                    "user_create_failed",
                    created.Errors.Select(e => e.Description));
            }
        }
        else
        {
            if (user.Status == UserStatus.Blocked)
                return ServiceResult<LoginResult>.Fail("blocked");

            if (string.IsNullOrWhiteSpace(user.FullName) && !string.IsNullOrWhiteSpace(fullName))
            {
                user.FullName = fullName.Trim();
                await _users.UpdateAsync(user);
            }
        }

        await ClaimPendingGifts(user);
        await _db.SaveChangesAsync();

        var isProvider = await _db.ProviderUsers
            .AnyAsync(x => x.UserId == user.Id && x.Status == AccountStatus.Active);

        var token = _tokens.CreateAccessToken(user, isProvider);

        return ServiceResult<LoginResult>.Ok(new LoginResult
        {
            AccessToken = token.Value,
            ExpiresIn = token.ExpiresInSeconds,
            User = Profile(user, isProvider)
        });
    }
}