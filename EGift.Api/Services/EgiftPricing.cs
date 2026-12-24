using EGift.Api.Contracts;
using EGift.Api.Data;
using EGift.Api.Models;

namespace EGift.Api.Services;

internal static class EgiftPricing
{
    public static ServiceResult<QuoteResponse> Calculate(Egift gift, PaymentMethod payment, int quantity)
    {
        var percent = payment.FixedDiscountPercent ?? gift.OtherDiscountPercent;
        if (percent < 0 || percent > 100 || gift.SellingPrice < 0)
            return ServiceResult<QuoteResponse>.Fail(ServiceError.InvalidConfiguration, "Invalid price configuration.");
        var subtotal = gift.SellingPrice * quantity;
        if (subtotal > MoneyColumn.Maximum)
            return ServiceResult<QuoteResponse>.Fail(ServiceError.InvalidInput, "Total is too large.");
        var unitDiscount = decimal.Round(gift.SellingPrice * percent / 100m, 2, MidpointRounding.AwayFromZero);
        var discount = unitDiscount * quantity;
        return ServiceResult<QuoteResponse>.Success(
            new QuoteResponse(gift.PublicId, payment.Code, quantity, gift.SellingPrice, percent, discount, subtotal - discount));
    }
}
