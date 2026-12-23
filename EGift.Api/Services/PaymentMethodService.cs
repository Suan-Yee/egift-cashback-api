using EGift.Api.Contracts;
using EGift.Api.Data;
using Microsoft.EntityFrameworkCore;
using EGift.Api.Services.Interfaces;

namespace EGift.Api.Services;

public sealed class PaymentMethodService(AppDbContext db) : IPaymentMethodService
{
    public Task<List<PaymentMethodResponse>> List(CancellationToken cancellationToken) =>
        db.PaymentMethods.AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Id)
            .Select(x => new PaymentMethodResponse(x.Code, x.Name, x.FixedDiscountPercent))
            .ToListAsync(cancellationToken);
}
