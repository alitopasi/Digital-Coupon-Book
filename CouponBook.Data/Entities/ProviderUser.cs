namespace CouponBook.Data.Entities;

public class ProviderUser
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int ProviderId { get; set; }
    public Provider Provider { get; set; } = null!;
    public ProviderUserType Type { get; set; }
    public AccountStatus Status { get; set; } = AccountStatus.Active;
}
