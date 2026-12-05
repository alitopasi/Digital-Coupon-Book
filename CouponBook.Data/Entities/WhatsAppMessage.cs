namespace CouponBook.Data.Entities;

public class WhatsAppMessage
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    public string MobileNumber { get; set; } = "";
    public string MessageType { get; set; } = "";
    public DateTime? SentAt { get; set; }

    public int? BookId { get; set; }
    public Book? Book { get; set; }

    public int? VoucherId { get; set; }
    public Voucher? Voucher { get; set; }
    public MessageDeliveryStatus DeliveryStatus { get; set; } = MessageDeliveryStatus.Pending;
    public string? ProviderReference { get; set; } //
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow; //
}
