using EGift.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/egifts/{publicId}/quote")]
public sealed class QuotesController(QuoteService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        string publicId, [FromQuery] string method, [FromQuery] int quantity, CancellationToken ct)
    {
        var result = await service.Get(publicId, method, quantity, ct);
        return result.Succeeded ? Ok(result.Value) : result.Failure.ToActionResult(this);
    }
}
