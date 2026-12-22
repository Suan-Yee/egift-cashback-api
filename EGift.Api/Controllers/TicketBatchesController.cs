using System.Security.Claims;
using EGift.Api.Contracts;
using EGift.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Controllers;

[ApiController]
[Authorize(Roles = "ADMIN")]
[Route("api/ticket-batches")]
public sealed class TicketBatchesController(TicketBatchService service) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateTicketBatchRequest request, CancellationToken ct)
    {
        var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var result = await service.Create(request, subject, ct);
        return result.Succeeded ? Ok(result.Value) : result.Failure.ToActionResult(this);
    }
}
