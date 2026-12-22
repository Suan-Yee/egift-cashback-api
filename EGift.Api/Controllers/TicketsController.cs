using System.Security.Claims;
using EGift.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tickets")]
public sealed class TicketsController(TicketService service) : ControllerBase
{
    private string? Subject => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct, [FromQuery] int skip = 0, [FromQuery] int take = 50)
    {
        var result = await service.List(Subject, skip, take, ct);
        if (!result.Succeeded) return result.Failure.ToActionResult(this);

        Response.Headers.CacheControl = "no-store";
        return Ok(result.Value);
    }

    [HttpGet("{publicId}/qr")]
    public async Task<IActionResult> Qr(string publicId, CancellationToken ct)
    {
        var result = await service.GetQr(publicId, Subject, ct);
        if (!result.Succeeded) return result.Failure.ToActionResult(this);

        Response.Headers.CacheControl = "no-store";
        return File(result.Value, "image/png");
    }
}
