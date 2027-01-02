using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace CouponBook.Api.Seeders;

public static class AdminSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        // Prevent concurrent admin creation
        await db.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(73492001)");

        // Check if an admin already exists
        var adminExists = await db.Admins.AnyAsync();

        if (adminExists)
            return;

        // Read first admin information
        var mobile = configuration["FirstAdmin:Mobile"];

        var fullName = configuration["FirstAdmin:FullName"];

        if (string.IsNullOrWhiteSpace(mobile) ||
            string.IsNullOrWhiteSpace(fullName))
        {
            throw new InvalidOperationException(
                "First admin configuration is missing.");
        }

        // Normalize mobile number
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

        // Validate Jordanian mobile number
        if (!Regex.IsMatch(mobile, @"^\+9627[0-9]{8}$"))
        {
            throw new InvalidOperationException(
                "Invalid first admin mobile number.");
        }

        // Create first admin
        var admin = new Admin
        {
            Name = fullName.Trim(),

            PhoneNumber = mobile,

            Email = null,

            PasswordHash = null,

            PhoneNumberConfirmed = false,

            IsActivated = false,

            IsActive = true,

            TwoFactorEnabled = true,

            ActivatedAt = null,

            CreatedAt = DateTime.UtcNow
        };

        _ = db.Admins.Add(admin);

        await db.SaveChangesAsync();

        await transaction.CommitAsync();

        Console.WriteLine(
            "First admin created successfully.");
    }
}