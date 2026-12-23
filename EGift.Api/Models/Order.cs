using EGift.Api.Models.Enums;

namespace EGift.Api.Models;

public sealed class Order
{
    public long Id { get; set; }
    public string PublicId { get; set; } = string.Empty;
    public long UserId { get; set; }
    public long EgiftId { get; set; }
    public short PaymentMethodId { get; set; }
    public required OrderBuyType BuyType { get; set; }
    public int Quantity { get; set; }
    public decimal FaceValue { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string BuyerName { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientPhone { get; set; } = string.Empty;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
}
