namespace CouponBook.Data.Entities;
public class ActivityLog
{
    public int Id { get; set; }
    public int? ActorId { get; set; }
    public ActorType ActorType { get; set; }
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public string EntityId { get; set; } = "";
    public int? AdminId { get; set; }
    public Admin? Admin { get; set; }
    public string Result { get; set; } = ""; //
    public string? Reason { get; set; } //
    public string? MetadataJson { get; set; }
    public string? Ip { get; set; } //
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}