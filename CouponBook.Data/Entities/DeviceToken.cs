namespace CouponBook.Data.Entities;

public class DeviceToken
{
    // Stores device tokens for sending push notifications via FCM
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string Token { get; set; } = "";
    public string Platform { get; set; } = "web";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
