namespace CouponBook.Data.Entities;

public class Notification
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    public string Type { get; set; } = "";
    public string Title { get; set; } = ""; //
    public string Body { get; set; } = ""; //
    public string? DataJson { get; set; } //
    public string Channel { get; set; } = "";
    public MessageDeliveryStatus Status { get; set; } = MessageDeliveryStatus.Pending;
    public DateTime? SentAt { get; set; }

    public int? ProviderUserId { get; set; }
    public ProviderUser? ProviderUser { get; set; }
    public bool IsRead { get; set; } //
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow; //
}
