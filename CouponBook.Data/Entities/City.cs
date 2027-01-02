namespace CouponBook.Data.Entities;

public class City
{
    public int Id { get; set; }
    public string NameAr { get; set; } = "";
    public string NameEn { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }

}
