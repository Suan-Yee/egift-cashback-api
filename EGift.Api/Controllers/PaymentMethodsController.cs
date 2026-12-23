using EGift.Api.Contracts;
using EGift.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Controllers;

[Authorize]
[Route("api/payment-methods")]
public sealed class PaymentMethodsController(IPaymentMethodService service) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<List<PaymentMethodResponse>>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<List<PaymentMethodResponse>>>> List(CancellationToken cancellationToken) =>
        Success(await service.List(cancellationToken), "Payment methods retrieved.");
}
