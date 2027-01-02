namespace CouponBook.Data.Entities;

public class Category
{
    public int Id { get; set; }

    public string NameAr { get; set; } = "";

    public string NameEn { get; set; } = "";

    // Built-in icon

    public string Icon { get; set; } = "";

    // Custom uploaded image

    public string? IconImageUrl { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
}