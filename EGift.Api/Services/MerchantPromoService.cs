using System.Text.RegularExpressions;
using EGift.Api.Contracts;
using EGift.Api.Data;
using EGift.Api.Models;
using EGift.Api.Models.Enums;
using EGift.Api.Security;
using EGift.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EGift.Api.Services;

public sealed class MerchantPromoService(AppDbContext db, PromoCodeProtector protector) : IMerchantPromoService
{
    public async Task<ServiceResult<MerchantTicketResponse>> Verify(string promoCode, string? subject, CancellationToken ct)
    {
        if (!await db.Users.AnyAsync(x => x.PublicId == subject && x.Role == UserRole.Merchant, ct))
            return ServiceResult<MerchantTicketResponse>.Fail(ServiceError.Forbidden);

        var result = await FindPromo(promoCode, DateTime.UtcNow, ct);
        return result.Succeeded
            ? ServiceResult<MerchantTicketResponse>.Success(ToResponse(result.Value))
            : ServiceResult<MerchantTicketResponse>.Fail(result.Failure.Error, result.Failure.Message);
    }

    public async Task<ServiceResult<MerchantTicketResponse>> Redeem(string promoCode, string? subject, CancellationToken ct)
    {
        var merchantId = await db.Users.Where(x => x.PublicId == subject && x.Role == UserRole.Merchant)
            .Select(x => (long?)x.Id).SingleOrDefaultAsync(ct);
        if (merchantId is null) return ServiceResult<MerchantTicketResponse>.Fail(ServiceError.Forbidden);

        var now = DateTime.UtcNow;
        var result = await FindPromo(promoCode, now, ct);
        if (!result.Succeeded)
            return ServiceResult<MerchantTicketResponse>.Fail(result.Failure.Error, result.Failure.Message);

        var ticket = result.Value;
        var today = DateOnly.FromDateTime(now);
        var changed = await db.Tickets
            .Where(x => x.Id == ticket.Id && x.Status == TicketStatus.Active && x.ExpiryDate >= today)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, TicketStatus.Used)
                .SetProperty(x => x.UsedAt, now)
                .SetProperty(x => x.RedeemedBy, merchantId.Value), ct);
        if (changed == 0)
            return ServiceResult<MerchantTicketResponse>.Fail(ServiceError.Conflict, "Ticket is no longer available for redemption.");

        ticket.Status = TicketStatus.Used;
        ticket.UsedAt = now;
        return ServiceResult<MerchantTicketResponse>.Success(ToResponse(ticket));
    }

    private async Task<ServiceResult<Ticket>> FindPromo(string promoCode, DateTime now, CancellationToken ct)
    {
        var code = promoCode.Trim().ToUpperInvariant();
        if (!Regex.IsMatch(code, @"\A[0-9]{6}[A-Z]{5}\z"))
            return ServiceResult<Ticket>.Fail(ServiceError.InvalidInput, "Enter a promo code with six digits followed by five letters.");

        var lookup = protector.Lookup(code);
        var ticket = await db.Tickets.AsNoTracking().SingleOrDefaultAsync(x => x.PromoLookup == lookup, ct);
        if (ticket is null) return ServiceResult<Ticket>.Fail(ServiceError.NotFound, "Promo code not found.");
        if (ticket.Status != TicketStatus.Active || ticket.ExpiryDate < DateOnly.FromDateTime(now))
            return ServiceResult<Ticket>.Fail(ServiceError.Conflict, "Ticket is used, revoked, or expired.");

        return ServiceResult<Ticket>.Success(ticket);
    }

    private static MerchantTicketResponse ToResponse(Ticket ticket) =>
        new(ticket.PublicId, ticket.CardNo, ticket.FaceValue, ticket.ExpiryDate, EnumText.Format(ticket.Status), ticket.UsedAt);
}
