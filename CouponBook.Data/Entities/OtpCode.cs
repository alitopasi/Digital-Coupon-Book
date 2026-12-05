namespace CouponBook.Data.Entities;

public class OtpCode
{
    public int Id { get; set; }
    public string MobileNumber { get; set; } = "";
    public string CodeHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public DateTime? UsedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
