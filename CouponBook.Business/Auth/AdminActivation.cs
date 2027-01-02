using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace CouponBook.Business.Auth;

public static class AdminActivation
{
    // Normalize Jordanian mobile number
    public static string NormalizeMobile(string mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile))
            return string.Empty;

        mobile = mobile.Trim()
            .Replace(" ", "")
            .Replace("-", "");

        if (mobile.StartsWith("00"))
        {
            mobile = "+" + mobile[2..];
        }

        if (mobile.Length == 10 &&
            mobile.StartsWith("07"))
        {
            mobile = "+962" + mobile[1..];
        }
        else if (mobile.Length == 12 &&
                 mobile.StartsWith("9627"))
        {
            mobile = "+" + mobile;
        }

        return mobile;
    }

    // Validate mobile number
    public static bool IsValidMobile(string mobile)
    {
        return Regex.IsMatch(
            NormalizeMobile(mobile),
            @"^\+9627[0-9]{8}$");
    }

    // Check if admin activation is completed
    public static bool IsComplete(Admin admin)
    {
        return admin.IsActivated &&
               !string.IsNullOrWhiteSpace(admin.Email) &&
               !string.IsNullOrWhiteSpace(admin.PasswordHash);
    }

    // Check if admin can start activation
    public static bool CanActivate(Admin admin)
    {
        return admin.IsActive &&
               !admin.IsActivated &&
               !string.IsNullOrWhiteSpace(admin.PhoneNumber);
    }

    // Find admin by mobile number
    public static async Task<Admin?> FindByMobileAsync(
        AppDbContext db,
        string mobile,
        CancellationToken ct = default)
    {
        var normalizedMobile = NormalizeMobile(mobile);

        if (!IsValidMobile(normalizedMobile))
            return null;

        return await db.Admins
            .SingleOrDefaultAsync(
                a => a.PhoneNumber == normalizedMobile,
                ct);
    }

    // Check email availability
    public static async Task<bool> EmailExistsAsync(
        AppDbContext db,
        string email,
        int adminId,
        CancellationToken ct = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        return await db.Admins.AnyAsync(
            a => a.Id != adminId &&
                 a.Email != null &&
                 a.Email.ToLower() == normalizedEmail,
            ct);
    }
}