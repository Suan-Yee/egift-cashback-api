using System.Security.Claims;
using EGift.Api.Contracts;
using EGift.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Controllers;

[Authorize]
[Route("api/tickets")]
public sealed class TicketsController(ITicketService service) : ApiControllerBase
{
    private string? Subject => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    [HttpGet]
    [ProducesResponseType<ApiResponse<List<TicketResponse>>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<List<TicketResponse>>>> List(
        CancellationToken ct, [FromQuery] int skip = 0, [FromQuery] int take = 50, [FromQuery] string? status = null)
    {
        var result = await service.List(Subject, skip, take, ct, status);
        if (!result.Succeeded) return Failure(result.Failure);

        Response.Headers.CacheControl = "no-store";
        return Success(result.Value, "Tickets retrieved.");
    }

    [HttpGet("{publicId}")]
    [ProducesResponseType<ApiResponse<TicketDetailResponse>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TicketDetailResponse>>> Get(string publicId, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        return Respond(await service.Get(publicId, Subject, ct), "Ticket retrieved.");
    }

    [HttpGet("{publicId}/qr")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, "image/png")]
    [ApiErrors(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Qr(string publicId, CancellationToken ct)
    {
        var result = await service.GetQr(publicId, Subject, ct);
        if (!result.Succeeded) return Failure(result.Failure);

        Response.Headers.CacheControl = "no-store";
        return File(result.Value, "image/png");
    }
}
