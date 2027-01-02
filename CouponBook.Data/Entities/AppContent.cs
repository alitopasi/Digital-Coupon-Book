namespace CouponBook.Data.Entities;

public class AppContent
{
    public int Id { get; set; }

    public string ContentType { get; set; } = "";

    public string Title { get; set; } = "";

    public string Body { get; set; } = "";

    public string? ImageUrl { get; set; }
    public string? LinkUrl { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}