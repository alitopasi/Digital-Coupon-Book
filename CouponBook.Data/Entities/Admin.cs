namespace CouponBook.Data.Entities;

public class Admin
{
    public int Id { get; set; }

    public string Email { get; set; } = "";

    public string Name { get; set; } = "";

    public string PasswordHash { get; set; } = "";

    public bool TwoFactorEnabled { get; set; } = true;
    public ICollection<ActivityLog> ActivityLogs { get; set; }
    = new List<ActivityLog>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}