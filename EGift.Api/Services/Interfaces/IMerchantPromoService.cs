using EGift.Api.Contracts;

namespace EGift.Api.Services.Interfaces;

public interface IMerchantPromoService
{
    Task<ServiceResult<MerchantTicketResponse>> Verify(string promoCode, string? subject, CancellationToken ct);
    Task<ServiceResult<MerchantTicketResponse>> Redeem(string promoCode, string? subject, CancellationToken ct);
}
