using EGift.Api.Contracts;
using EGift.Api.Data;
using EGift.Api.Models;
using EGift.Api.Models.Enums;
using EGift.Api.Security;
using Microsoft.EntityFrameworkCore;
using EGift.Api.Services.Interfaces;

namespace EGift.Api.Services;

public sealed class TicketService(AppDbContext db, PromoCodeProtector protector) : ITicketService
{
    public async Task<ServiceResult<List<TicketResponse>>> List(string? subject, int skip, int take, CancellationToken ct, string? status = null)
    {
        if (skip < 0 || take is < 1 or > 100) return ServiceResult<List<TicketResponse>>.Fail(ServiceError.InvalidInput, "Skip must be non-negative and take must be between 1 and 100.");
        if (status is not (null or "used" or "unused"))
            return ServiceResult<List<TicketResponse>>.Fail(ServiceError.InvalidInput, "Choose used or unused.");

        var phone = await FindAccountPhone(subject, ct);
        if (phone is null) return ServiceResult<List<TicketResponse>>.Fail(ServiceError.Forbidden);
        var query = OwnedTickets(phone);
        if (status == "used") query = query.Where(t => t.Status == TicketStatus.Used);
        if (status == "unused")
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            query = query.Where(t => t.Status == TicketStatus.Active && t.ExpiryDate >= today);
        }
        var tickets = await query.OrderBy(t => t.Id).Skip(skip).Take(take).ToListAsync(ct);
        return ServiceResult<List<TicketResponse>>.Success(tickets.Select(t => new TicketResponse(t.PublicId, t.CardNo, t.FaceValue, t.ExpiryDate, EnumText.Format(t.Status))).ToList());
    }

    public async Task<ServiceResult<TicketDetailResponse>> Get(string publicId, string? subject, CancellationToken ct)
    {
        var phone = await FindAccountPhone(subject, ct);
        if (phone is null) return ServiceResult<TicketDetailResponse>.Fail(ServiceError.Forbidden);
        var ticket = await FindOwnedTicket(publicId, phone, ct);
        if (ticket is null) return ServiceResult<TicketDetailResponse>.Fail(ServiceError.NotFound, "Ticket not found.");
        return ServiceResult<TicketDetailResponse>.Success(new(ticket.PublicId, ticket.CardNo,
            ticket.FaceValue, ticket.ExpiryDate, EnumText.Format(ticket.Status), protector.Decrypt(ticket.PromoEnc)));
    }
    public async Task<ServiceResult<byte[]>> GetQr(string publicId, string? subject, CancellationToken ct)
    {
        var phone = await FindAccountPhone(subject, ct);
        if (phone is null) return ServiceResult<byte[]>.Fail(ServiceError.Forbidden);
        var ticket = await FindOwnedTicket(publicId, phone, ct);
        if (ticket is null) return ServiceResult<byte[]>.Fail(ServiceError.NotFound, "Ticket not found.");
        return ServiceResult<byte[]>.Success(TicketQr.CreatePng(protector.Decrypt(ticket.PromoEnc)));
    }

    private Task<string?> FindAccountPhone(string? subject, CancellationToken ct) =>
        db.Users.AsNoTracking().Where(user => user.PublicId == subject)
            .Select(user => user.Phone).SingleOrDefaultAsync(ct);

    private IQueryable<Ticket> OwnedTickets(string phone) =>
        db.Tickets.AsNoTracking().Where(ticket => ticket.OwnerPhone == phone);

    private Task<Ticket?> FindOwnedTicket(string publicId, string phone, CancellationToken ct) =>
        OwnedTickets(phone).SingleOrDefaultAsync(ticket => ticket.PublicId == publicId, ct);
}
