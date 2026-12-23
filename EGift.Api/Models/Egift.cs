using EGift.Api.Models.Enums;

namespace EGift.Api.Models;

public sealed class Egift
{
    public long Id { get; set; }
    public string PublicId { get; set; } = Guid.NewGuid().ToString();
    public string CardNo { get; internal set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Amount { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal OtherDiscountPercent { get; set; }
    public int Quantity { get; set; }
    public int Sold { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public int SelfMaxBuyLimit { get; set; }
    public int GiftMaxBuyLimit { get; set; }
    public int GiftPerRecipientLimit { get; set; }
    public EgiftStatus Status { get; set; } = EgiftStatus.Active;
    public int Version { get; set; } = 1;
    public long CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
