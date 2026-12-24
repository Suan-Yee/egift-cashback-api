using EGift.Api.Contracts;
using EGift.Api.Security;
using EGift.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EGift.Api.Controllers;

[Authorize(Roles = "MERCHANT")]
[EnableRateLimiting("merchant-promo")]
[Route("api/merchant/promo-codes")]
public sealed class MerchantPromoController(IMerchantPromoService service) : ApiControllerBase
{
    private string? Subject => User.SubjectId();

    [HttpPost("verify")]
    [ProducesResponseType<ApiResponse<MerchantTicketResponse>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
        StatusCodes.Status404NotFound, StatusCodes.Status409Conflict, StatusCodes.Status415UnsupportedMediaType, StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ApiResponse<MerchantTicketResponse>>> Verify(PromoCodeRequest request, CancellationToken ct) =>
        Respond(await service.Verify(request.PromoCode, Subject, ct), "Promo code is valid.");

    [HttpPost("redeem")]
    [ProducesResponseType<ApiResponse<MerchantTicketResponse>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
        StatusCodes.Status404NotFound, StatusCodes.Status409Conflict, StatusCodes.Status415UnsupportedMediaType, StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ApiResponse<MerchantTicketResponse>>> Redeem(PromoCodeRequest request, CancellationToken ct) =>
        Respond(await service.Redeem(request.PromoCode, Subject, ct), "Ticket redeemed.");
}
