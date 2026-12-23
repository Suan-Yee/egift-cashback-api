using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace EGift.Api.Contracts;

public abstract class EgiftFields
{
    [Required, StringLength(150)] public string Title { get; set; } = string.Empty;
    [StringLength(16000)] public string? Description { get; set; }
    public decimal Amount { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal OtherDiscountPercent { get; set; }
    public int Quantity { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public int SelfMaxBuyLimit { get; set; }
    public int GiftMaxBuyLimit { get; set; }
    public int GiftPerRecipientLimit { get; set; }
    public string Status { get; set; } = "ACTIVE";
}

public sealed class CreateEgiftRequest : EgiftFields;

public sealed class UpdateEgiftRequest : EgiftFields
{
    public int Version { get; set; }
}

[JsonDerivedType(typeof(AdminEgiftResponse))]
public record EgiftResponse(
    string PublicId, string CardNo, string Title, string? Description,
    decimal Amount, decimal SellingPrice, decimal OtherDiscountPercent,
    int AvailableQuantity, DateOnly ExpiryDate);

public sealed record AdminEgiftResponse(
    string PublicId, string CardNo, string Title, string? Description,
    decimal Amount, decimal SellingPrice, decimal OtherDiscountPercent,
    int AvailableQuantity, DateOnly ExpiryDate,
    int Quantity, int Sold, int SelfMaxBuyLimit, int GiftMaxBuyLimit,
    int GiftPerRecipientLimit, string Status, int Version, DateTime CreatedAt, DateTime UpdatedAt)
    : EgiftResponse(PublicId, CardNo, Title, Description, Amount, SellingPrice,
        OtherDiscountPercent, AvailableQuantity, ExpiryDate)
{
    public EgiftResponse ToCatalog() => new(PublicId, CardNo, Title, Description,
        Amount, SellingPrice, OtherDiscountPercent, AvailableQuantity, ExpiryDate);
}
