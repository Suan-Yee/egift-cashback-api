using EGift.Api.Contracts;

namespace EGift.Api.Services.Interfaces;

public interface ITicketService
{
    Task<ServiceResult<List<TicketResponse>>> List(string? subject, int skip, int take, CancellationToken ct, string? status = null);
    Task<ServiceResult<TicketDetailResponse>> Get(string publicId, string? subject, CancellationToken ct);
    Task<ServiceResult<byte[]>> GetQr(string publicId, string? subject, CancellationToken ct);
}
