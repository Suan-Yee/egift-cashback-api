using EGift.Api.Contracts;

namespace EGift.Api.Services.Interfaces;

public interface IQuoteService
{
    Task<ServiceResult<QuoteResponse>> Get(string publicId, string method, int quantity, CancellationToken ct);
}
