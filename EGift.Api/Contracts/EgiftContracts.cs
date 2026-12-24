using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace EGift.Api.Contracts;

public interface IEgiftFields
{
    string Title { get; }
    string? Description { get; }
    decimal Amount { get; }
    decimal SellingPrice { get; }
    decimal OtherDiscountPercent { get; }
    int Quantity { get; }
    DateOnly ExpiryDate { get; }
    int SelfMaxBuyLimit { get; }
    int GiftMaxBuyLimit { get; }
    int GiftPerRecipientLimit { get; }
    string Status { get; }
}

public abstract class EgiftFields : IEgiftFields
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

public sealed class UpdateEgiftRequest : IEgiftFields
{
    [Required, StringLength(150)] public required string Title { get; set; }
    [StringLength(16000)] public string? Description { get; set; }
    public required decimal Amount { get; set; }
    public required decimal SellingPrice { get; set; }
    public required decimal OtherDiscountPercent { get; set; }
    public required int Quantity { get; set; }
    public required DateOnly ExpiryDate { get; set; }
    public required int SelfMaxBuyLimit { get; set; }
    public required int GiftMaxBuyLimit { get; set; }
    public required int GiftPerRecipientLimit { get; set; }
    [Required] public required string Status { get; set; }
    public required int Version { get; set; }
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
