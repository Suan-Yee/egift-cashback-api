namespace EGift.Api.Models;

public sealed class Order
{
    public long Id { get; set; }
    public string PublicId { get; set; } = string.Empty;
    public long UserId { get; set; }
    public long EgiftId { get; set; }
    public string BuyType { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal FaceValue { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal OtherDiscountPercent { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? TotalAmount { get; set; }
    public string BuyerName { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientPhone { get; set; } = string.Empty;
    public string Status { get; set; } = "PENDING";
    public string IdempotencyKey { get; set; } = string.Empty;
    public byte[] RequestHash { get; set; } = Array.Empty<byte>();
    public DateTime ReservedUntil { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
}
