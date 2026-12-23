using EGift.Api.Contracts;

namespace EGift.Api.Services.Interfaces;

public interface ITicketBatchService
{
    Task<ServiceResult<TicketBatchResponse>> Create(CreateTicketBatchRequest request, string? subject, CancellationToken ct);
}
