using EGift.Api.Contracts;
using EGift.Api.Data;
using EGift.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace EGift.Api.Services;

public sealed class TicketService(AppDbContext db, PromoCodeProtector protector)
{
    private async Task<string?> VerifiedPhone(string? subject, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(subject)) return null;
        return await db.Users.AsNoTracking().Where(u => u.PublicId == subject && u.PhoneVerifiedAt != null).Select(u => u.Phone).SingleOrDefaultAsync(ct);
    }
    public async Task<ServiceResult<List<TicketResponse>>> List(string? subject, int skip, int take, CancellationToken ct)
    {
        if (skip < 0 || take is < 1 or > 100) return ServiceResult<List<TicketResponse>>.Fail(ServiceError.InvalidInput);
        var phone = await VerifiedPhone(subject, ct);
        if (phone is null) return ServiceResult<List<TicketResponse>>.Fail(ServiceError.Forbidden);
        var tickets = await db.Tickets.AsNoTracking().Where(t => t.OwnerPhone == phone).OrderBy(t => t.Id).Skip(skip).Take(take).ToListAsync(ct);
        return ServiceResult<List<TicketResponse>>.Success(tickets.Select(t => new TicketResponse(t.PublicId, t.CardNo, t.FaceValue, t.ExpiryDate, t.Status, protector.Decrypt(t.PromoEnc))).ToList());
    }
    public async Task<ServiceResult<byte[]>> GetQr(string publicId, string? subject, CancellationToken ct)
    {
        var phone = await VerifiedPhone(subject, ct);
        if (phone is null) return ServiceResult<byte[]>.Fail(ServiceError.Forbidden);
        var ticket = await db.Tickets.AsNoTracking().SingleOrDefaultAsync(t => t.PublicId == publicId && t.OwnerPhone == phone, ct);
        if (ticket is null) return ServiceResult<byte[]>.Fail(ServiceError.NotFound);
        return ServiceResult<byte[]>.Success(TicketQr.CreatePng(protector.Decrypt(ticket.PromoEnc)));
    }
}
