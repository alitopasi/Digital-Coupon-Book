namespace CouponBook.Data.Entities;

public class Gift
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public int SenderUserId { get; set; }
    public User Sender { get; set; } = null!;
    public int? RecipientUserId { get; set; }
    public User? Recipient { get; set; }
    public string RecipientMobile { get; set; } = "";
    public string? Message { get; set; }
    public GiftStatus Status { get; set; } = GiftStatus.Sent;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClaimedAt { get; set; }
}
