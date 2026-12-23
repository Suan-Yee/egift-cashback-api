using EGift.Api.Contracts;
using EGift.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Controllers;

[Authorize]
[Route("api/egifts/{publicId}/quote")]
public sealed class QuotesController(IQuoteService service) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<QuoteResponse>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<QuoteResponse>>> Get(
        string publicId, [FromQuery] string method, [FromQuery] int quantity, CancellationToken ct) =>
        Respond(await service.Get(publicId, method, quantity, ct), "Quote calculated.");
}
