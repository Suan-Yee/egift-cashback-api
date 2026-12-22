using EGift.Api.Contracts;
using EGift.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace EGift.Api.Services;

public sealed class PaymentMethodService(AppDbContext db)
{
    public Task<List<PaymentMethodResponse>> List(CancellationToken cancellationToken) =>
        db.PaymentMethods.AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Id)
            .Select(x => new PaymentMethodResponse(x.Id, x.Code, x.Name, x.FixedDiscountPercent))
            .ToListAsync(cancellationToken);
}
