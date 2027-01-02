namespace CouponBook.Data.Entities;
public class Provider
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string LogoUrl { get; set; } = "";
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public string ContactPerson { get; set; } = "";
    public string Phone { get; set; } = "";
    public string WorkingHours { get; set; } = "";
    // Provider Location

    public string? Address { get; set; }

    public string? MapLink { get; set; }
    public AccountStatus Status { get; set; } = AccountStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow; //
    public List<Voucher> Vouchers { get; set; } = new();
}
