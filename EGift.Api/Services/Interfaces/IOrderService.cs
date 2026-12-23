using EGift.Api.Contracts;

namespace EGift.Api.Services.Interfaces;

public interface IOrderService
{
    Task<ServiceResult<OrderResponse>> Checkout(CheckoutRequest request, string? subject, CancellationToken ct);
    Task<ServiceResult<OrderResponse>> Pay(string publicId, string? subject, CancellationToken ct);
    Task<ServiceResult<List<OrderResponse>>> History(string? subject, int skip, int take, CancellationToken ct);
}
