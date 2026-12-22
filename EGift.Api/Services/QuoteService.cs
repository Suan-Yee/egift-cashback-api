using EGift.Api.Contracts;
using EGift.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace EGift.Api.Services;

public sealed class QuoteService(AppDbContext db)
{
    public async Task<ServiceResult<QuoteResponse>> Get(string publicId, string method, int quantity, CancellationToken ct)
    {
        if (quantity <= 0 || string.IsNullOrWhiteSpace(method)) return ServiceResult<QuoteResponse>.Fail(ServiceError.InvalidInput, "Invalid quantity or payment method.");
        var gift = await db.Egifts.AsNoTracking().SingleOrDefaultAsync(x => x.PublicId == publicId, ct);
        if (gift is null || gift.Status != "ACTIVE" || gift.ExpiryDate < DateOnly.FromDateTime(DateTime.UtcNow)) return ServiceResult<QuoteResponse>.Fail(ServiceError.NotFound);
        if (quantity > gift.Quantity - gift.Sold) return ServiceResult<QuoteResponse>.Fail(ServiceError.Conflict, "Insufficient stock.");
        method = method.Trim();
        var payment = await db.PaymentMethods.AsNoTracking().SingleOrDefaultAsync(x => x.Code == method && x.IsActive, ct);
        if (payment is null) return ServiceResult<QuoteResponse>.Fail(ServiceError.NotFound);
        var percent = payment.FixedDiscountPercent ?? gift.OtherDiscountPercent;
        if (percent < 0 || percent > 100 || gift.SellingPrice < 0) return ServiceResult<QuoteResponse>.Fail(ServiceError.InvalidConfiguration, "Invalid price configuration.");
        var subtotal = gift.SellingPrice * quantity;
        if (subtotal > 99999999999999999.99m) return ServiceResult<QuoteResponse>.Fail(ServiceError.InvalidInput, "Total is too large.");
        var unitDiscount = decimal.Round(gift.SellingPrice * percent / 100m, 2, MidpointRounding.AwayFromZero);
        var discount = unitDiscount * quantity;
        return ServiceResult<QuoteResponse>.Success(new QuoteResponse(gift.PublicId, payment.Code, quantity, gift.SellingPrice, percent, discount, subtotal - discount, gift.Version));
    }
}
