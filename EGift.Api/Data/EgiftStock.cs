using EGift.Api.Models;
using EGift.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EGift.Api.Data;

internal static class EgiftStock
{
    internal static Task<int> TakeStock(this IQueryable<Egift> gifts, int quantity, DateTime now, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(now);
        return gifts.Where(gift => gift.Status == EgiftStatus.Active && gift.ExpiryDate >= today &&
                gift.Quantity - gift.Sold >= quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(gift => gift.Sold, gift => gift.Sold + quantity)
                .SetProperty(gift => gift.UpdatedAt, now), ct);
    }
}
