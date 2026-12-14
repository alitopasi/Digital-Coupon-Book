namespace CouponBook.Data.Entities;

public class Admin
{
    public int Id { get; set; }

    public string Email { get; set; } = "";

    public string Name { get; set; } = "";

    public string PasswordHash { get; set; } = "";

    public bool TwoFactorEnabled { get; set; } = true;

    public ICollection<Voucher> Vouchers { get; set; } = new List<Voucher>();

    public ICollection<Provider> Providers { get; set; } = new List<Provider>();

    public ICollection<Category> Categories { get; set; } = new List<Category>();

    public ICollection<Book> Books { get; set; } = new List<Book>();

    public ICollection<PromoCode> PromoCodes { get; set; } = new List<PromoCode>();

    public ICollection<AppContent> AppContents { get; set; } = new List<AppContent>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}