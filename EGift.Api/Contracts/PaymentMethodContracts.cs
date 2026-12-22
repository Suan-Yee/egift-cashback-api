namespace EGift.Api.Contracts;

public sealed record PaymentMethodResponse(short Id, string Code, string Name, decimal? FixedDiscountPercent);
