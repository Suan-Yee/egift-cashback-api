namespace EGift.Api.Contracts;

public sealed record QuoteResponse(string EgiftPublicId, string PaymentMethodCode, int Quantity, decimal UnitPrice, decimal DiscountPercent, decimal DiscountAmount, decimal TotalAmount, int Version);
