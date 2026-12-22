namespace EGift.Api.Models;

public sealed class PurchaseCounter
{
    public long EgiftId { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int Count { get; set; }
    public DateTime UpdatedAt { get; set; }
}
