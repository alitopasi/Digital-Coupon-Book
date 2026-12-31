namespace CouponBook.Data.Entities;

public class AdminActivationToken
{
    public int Id { get; set; }

    public int AdminId { get; set; }

    public Admin Admin { get; set; } = null!;

    public string MobileNumber { get; set; } = "";

    // OTP verification
    public string? ProtectedOtpCode { get; set; }

    public DateTime? OtpExpiresAt { get; set; }

    public int OtpAttempts { get; set; } = 0;

    public bool IsOtpVerified { get; set; } = false;

    // OTP request limits
    public int RequestCount { get; set; } = 0;

    public DateTime? LastRequestedAt { get; set; }

    public DateTime? RequestWindowStart { get; set; }

    // Temporary setup token
    public string? SetupTokenHash { get; set; }

    public DateTime? SetupTokenExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}