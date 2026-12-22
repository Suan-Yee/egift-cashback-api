using EGift.Api.Contracts;
using EGift.Api.Data;
using EGift.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EGift.Api.Services;

public sealed class EgiftService(AppDbContext db)
{
    private static EgiftResponse ToResponse(Egift e) => new(e.Id, e.PublicId, e.Title, e.Description, e.Amount, e.SellingPrice, e.OtherDiscountPercent, e.Quantity, e.Sold, e.ExpiryDate, e.SelfMaxBuyLimit, e.GiftMaxBuyLimit, e.GiftPerRecipientLimit, e.Status, e.Version, e.CreatedBy, e.CreatedAt, e.UpdatedAt);
    public async Task<List<EgiftResponse>> List(bool includeInactive, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var query = db.Set<Egift>().AsNoTracking().AsQueryable();
        if (!includeInactive) query = query.Where(x => x.Status == "ACTIVE" && x.ExpiryDate >= today);
        return (await query.OrderBy(x => x.Id).ToListAsync(ct)).Select(ToResponse).ToList();
    }

    public async Task<EgiftResponse?> Get(string publicId, bool includeInactive, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var query = db.Set<Egift>().AsNoTracking().Where(x => x.PublicId == publicId);
        if (!includeInactive) query = query.Where(x => x.Status == "ACTIVE" && x.ExpiryDate >= today);
        var gift = await query.SingleOrDefaultAsync(ct);
        return gift is null ? null : ToResponse(gift);
    }

    public async Task<ServiceResult<EgiftResponse>> Create(EgiftRequest request, string? subject, CancellationToken ct)
    {
        if (!Valid(request)) return ServiceResult<EgiftResponse>.Fail(ServiceError.InvalidInput, "Invalid eGift fields.");
        var creatorId = await db.Users.Where(x => x.PublicId == subject && x.Role == "ADMIN").Select(x => (long?)x.Id).SingleOrDefaultAsync(ct);
        if (creatorId is null) return ServiceResult<EgiftResponse>.Fail(ServiceError.Unauthenticated);
        var gift = new Egift { CreatedBy = creatorId.Value };
        Apply(gift, request);
        db.Set<Egift>().Add(gift);
        await db.SaveChangesAsync(ct);
        return ServiceResult<EgiftResponse>.Success(ToResponse(gift));
    }

    public async Task<ServiceResult<EgiftResponse>> Update(string publicId, EgiftRequest request, CancellationToken ct)
    {
        if (!Valid(request) || request.Version < 1) return ServiceResult<EgiftResponse>.Fail(ServiceError.InvalidInput, "Invalid eGift fields or version.");
        var gift = await db.Set<Egift>().SingleOrDefaultAsync(x => x.PublicId == publicId, ct);
        if (gift is null) return ServiceResult<EgiftResponse>.Fail(ServiceError.NotFound);
        if (request.Version != gift.Version || gift.Version == int.MaxValue) return ServiceResult<EgiftResponse>.Fail(ServiceError.Conflict, "eGift version changed.");
        if (request.Quantity < gift.Sold) return ServiceResult<EgiftResponse>.Fail(ServiceError.InvalidInput, "Quantity cannot be below sold stock.");
        Apply(gift, request);
        gift.Version++;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult<EgiftResponse>.Fail(ServiceError.Conflict, "eGift version changed."); }
        return ServiceResult<EgiftResponse>.Success(ToResponse(gift));
    }

    private static void Apply(Egift gift, EgiftRequest request)
    {
        gift.Title = request.Title.Trim();
        gift.Description = request.Description;
        gift.Amount = request.Amount;
        gift.SellingPrice = request.SellingPrice;
        gift.OtherDiscountPercent = request.OtherDiscountPercent;
        gift.Quantity = request.Quantity;
        gift.ExpiryDate = request.ExpiryDate;
        gift.SelfMaxBuyLimit = request.SelfMaxBuyLimit;
        gift.GiftMaxBuyLimit = request.GiftMaxBuyLimit;
        gift.GiftPerRecipientLimit = request.GiftPerRecipientLimit;
        gift.Status = request.Status;
        gift.UpdatedAt = DateTime.UtcNow;
    }

    private static bool Valid(EgiftRequest r) =>
    !string.IsNullOrWhiteSpace(r.Title) && r.Title.Length <= 150 &&
    (r.Description is null || r.Description.Length <= 16000) &&
    r.Amount > 0 && r.Amount <= 99999999999999999.99m && decimal.Round(r.Amount, 2) == r.Amount &&
    r.SellingPrice > 0 && r.SellingPrice <= r.Amount && decimal.Round(r.SellingPrice, 2) == r.SellingPrice &&
    r.OtherDiscountPercent >= 0 && r.OtherDiscountPercent <= 100 && decimal.Round(r.OtherDiscountPercent, 2) == r.OtherDiscountPercent &&
    r.Quantity >= 0 && r.SelfMaxBuyLimit >= 0 && r.GiftMaxBuyLimit >= 0 && r.GiftPerRecipientLimit >= 0 &&
    r.ExpiryDate != default && (r.Status == "INACTIVE" || r.ExpiryDate >= DateOnly.FromDateTime(DateTime.UtcNow)) &&
    (r.Status == "ACTIVE" || r.Status == "INACTIVE");
}
