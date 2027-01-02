namespace CouponBook.Data.Entities;

public class AdminPasswordResetToken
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

    // Temporary password reset token
    public string? ResetTokenHash { get; set; }

    public DateTime? ResetTokenExpiresAt { get; set; }

    // Token usage
    public DateTime? UsedAt { get; set; }

    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;
}