using EGift.Api.Contracts;

namespace EGift.Api.Services.Interfaces;

public interface IEgiftService
{
    Task<List<AdminEgiftResponse>> List(bool includeInactive, int skip, int take, CancellationToken ct);
    Task<AdminEgiftResponse?> Get(string publicId, bool includeInactive, CancellationToken ct);
    Task<ServiceResult<AdminEgiftResponse>> Create(CreateEgiftRequest request, string? subject, CancellationToken ct);
    Task<ServiceResult<AdminEgiftResponse>> Update(string publicId, UpdateEgiftRequest request, CancellationToken ct);
}
