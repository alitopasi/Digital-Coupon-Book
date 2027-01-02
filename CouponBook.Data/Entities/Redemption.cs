namespace CouponBook.Data.Entities;
public class Redemption
{
    public int Id { get; set; }
    public int CustomerVoucherId { get; set; }
    public CustomerVoucher CustomerVoucher { get; set; } = null!;
    public int ProviderId { get; set; }
    public Provider Provider { get; set; } = null!;
    public int ProviderUserId { get; set; }
    public ProviderUser ProviderUser { get; set; } = null!;
    // Scanner information at redemption time

    public int? ScannerUserIdSnapshot { get; set; }

    public string? ScannerNameSnapshot { get; set; }
    public DateTime RedeemedAt { get; set; } = DateTime.UtcNow;
    public decimal FaceValueSnapshot { get; set; }
    public decimal? BillAmount { get; set; }
    public RedemptionStatus Status { get; set; } = RedemptionStatus.Used;
    public DateTime? ReversedAt { get; set; }
    public int? ReversedByUserId { get; set; } // Identifies the user who reversed the redemption
    public string? ReversalReason { get; set; }
}
