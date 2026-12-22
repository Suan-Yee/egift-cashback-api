using System.ComponentModel.DataAnnotations;

namespace EGift.Api.Contracts;

public sealed class EgiftRequest
{
    [Required, StringLength(150)] public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Amount { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal OtherDiscountPercent { get; set; }
    public int Quantity { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public int SelfMaxBuyLimit { get; set; }
    public int GiftMaxBuyLimit { get; set; }
    public int GiftPerRecipientLimit { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public int Version { get; set; }
}
public sealed record EgiftResponse(long Id, string PublicId, string Title, string? Description, decimal Amount, decimal SellingPrice, decimal OtherDiscountPercent, int Quantity, int Sold, DateOnly ExpiryDate, int SelfMaxBuyLimit, int GiftMaxBuyLimit, int GiftPerRecipientLimit, string Status, int Version, long CreatedBy, DateTime CreatedAt, DateTime UpdatedAt);
