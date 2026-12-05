namespace CouponBook.Data.Entities;

public class PromoCodeBook
{
    public int Id { get; set; }
    public int PromoCodeId { get; set; }
    public PromoCode PromoCode { get; set; } = null!;
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
}
