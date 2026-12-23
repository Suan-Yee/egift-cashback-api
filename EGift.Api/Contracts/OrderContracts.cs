using System.ComponentModel.DataAnnotations;
using EGift.Api.Validation;

namespace EGift.Api.Contracts;

public sealed record CheckoutRequest(
    [Required, StringLength(36)] string EgiftPublicId,
    [Required, StringLength(20)] string PaymentMethodCode,
    [Required, RegularExpression("SELF|GIFT")] string BuyType,
    [Range(1, 1000)] int Quantity,
    [Required, StringLength(64), RegularExpression("[A-Za-z0-9_-]+")] string IdempotencyKey,
    [StringLength(100)] string? RecipientName = null,
    [InternationalPhone] string? RecipientPhone = null);

public sealed record OrderResponse(
    string PublicId, string EgiftPublicId, string PaymentMethodCode, string BuyType,
    int Quantity, decimal UnitPrice, decimal DiscountAmount, decimal TotalAmount,
    string RecipientPhone, string Status, DateTime CreatedAt, DateTime? PaidAt);
