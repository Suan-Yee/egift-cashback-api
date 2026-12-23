using EGift.Api.Contracts;
using EGift.Api.Data;
using EGift.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;
using EGift.Api.Services.Interfaces;

namespace EGift.Api.Services;

public sealed class QuoteService(AppDbContext db) : IQuoteService
{
    public async Task<ServiceResult<QuoteResponse>> Get(string publicId, string method, int quantity, CancellationToken ct)
    {
        if (quantity <= 0 || string.IsNullOrWhiteSpace(method)) return ServiceResult<QuoteResponse>.Fail(ServiceError.InvalidInput, "Provide a positive quantity and a payment method code.");
        var gift = await db.Egifts.AsNoTracking().SingleOrDefaultAsync(x => x.PublicId == publicId, ct);
        if (gift is null || gift.Status != EgiftStatus.Active || gift.ExpiryDate < DateOnly.FromDateTime(DateTime.UtcNow)) return ServiceResult<QuoteResponse>.Fail(ServiceError.NotFound, "Active eGift not found.");
        if (quantity > gift.Quantity - gift.Sold) return ServiceResult<QuoteResponse>.Fail(ServiceError.Conflict, "Insufficient stock.");
        method = method.Trim();
        var payment = await db.PaymentMethods.AsNoTracking().SingleOrDefaultAsync(x => x.Code == method && x.IsActive, ct);
        if (payment is null) return ServiceResult<QuoteResponse>.Fail(ServiceError.NotFound, "Payment method not found or inactive.");
        return EgiftPricing.Calculate(gift, payment, quantity);
    }
}
