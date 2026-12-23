using System.Security.Claims;
using EGift.Api.Contracts;
using EGift.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Controllers;

[Authorize(Roles = "ADMIN")]
[Route("api/ticket-batches")]
public sealed class TicketBatchesController(ITicketBatchService service) : ApiControllerBase
{
    [HttpPost]
    [ProducesResponseType<ApiResponse<TicketBatchResponse>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict, StatusCodes.Status415UnsupportedMediaType)]
    public async Task<ActionResult<ApiResponse<TicketBatchResponse>>> Create(CreateTicketBatchRequest request, CancellationToken ct)
    {
        var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Respond(await service.Create(request, subject, ct), "Ticket batch ready.");
    }
}
