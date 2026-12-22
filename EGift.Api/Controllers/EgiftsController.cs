using System.Security.Claims;
using EGift.Api.Contracts;
using EGift.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/egifts")]
public sealed class EgiftsController(EgiftService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) =>
        Ok(await service.List(User.IsInRole("ADMIN"), ct));

    [HttpGet("{publicId}")]
    public async Task<IActionResult> Get(string publicId, CancellationToken ct)
    {
        var gift = await service.Get(publicId, User.IsInRole("ADMIN"), ct);
        return gift is null ? NotFound() : Ok(gift);
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Create(EgiftRequest request, CancellationToken ct)
    {
        var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var result = await service.Create(request, subject, ct);
        if (!result.Succeeded) return result.Failure.ToActionResult(this);

        return CreatedAtAction(nameof(Get), new { publicId = result.Value.PublicId }, result.Value);
    }

    [HttpPut("{publicId}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Update(string publicId, EgiftRequest request, CancellationToken ct)
    {
        var result = await service.Update(publicId, request, ct);
        return result.Succeeded ? Ok(result.Value) : result.Failure.ToActionResult(this);
    }
}

