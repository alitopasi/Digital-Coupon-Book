namespace CouponBook.Data.Entities;

public class PromoCode
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public PromoDiscountType DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public int TotalUsageLimit { get; set; }
    public int PerCustomerLimit { get; set; } = 1;
    public bool IsActive { get; set; } = true; //Status
    public List<PromoCodeBook> Books { get; set; } = new();
}
