namespace EGift.Api.Contracts;

public sealed record PaymentMethodResponse(string Code, string Name, decimal? FixedDiscountPercent);
