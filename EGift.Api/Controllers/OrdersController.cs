using System.Security.Claims;
using EGift.Api.Contracts;
using EGift.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Controllers;

[Authorize(Roles = "CUSTOMER")]
[Route("api/orders")]
public sealed class OrdersController(IOrderService service) : ApiControllerBase
{
    private string? Subject => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    [HttpPost("checkout")]
    [ProducesResponseType<ApiResponse<OrderResponse>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
        StatusCodes.Status404NotFound, StatusCodes.Status409Conflict, StatusCodes.Status415UnsupportedMediaType)]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> Checkout(CheckoutRequest request, CancellationToken ct) =>
        Respond(await service.Checkout(request, Subject, ct), "Checkout ready.");

    [HttpPost("{publicId}/pay")]
    [ProducesResponseType<ApiResponse<OrderResponse>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound,
        StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> Pay(string publicId, CancellationToken ct) =>
        Respond(await service.Pay(publicId, Subject, ct), "Payment completed.");

    [HttpGet("history")]
    [ProducesResponseType<ApiResponse<List<OrderResponse>>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<List<OrderResponse>>>> History(
        CancellationToken ct, [FromQuery] int skip = 0, [FromQuery] int take = 50)
    {
        Response.Headers.CacheControl = "no-store";
        return Respond(await service.History(Subject, skip, take, ct), "Purchase history retrieved.");
    }
}
