using EGift.Api.Contracts;

namespace EGift.Api.Services.Interfaces;

public interface IPaymentMethodService
{
    Task<List<PaymentMethodResponse>> List(CancellationToken cancellationToken);
}
