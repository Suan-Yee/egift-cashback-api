using System.Security.Claims;
using EGift.Api.Contracts;
using EGift.Api.Services;
using EGift.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Controllers;

[Authorize]
[Route("api/egifts")]
public sealed class EgiftsController(IEgiftService service) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<List<EgiftResponse>>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<List<EgiftResponse>>>> List(CancellationToken ct, [FromQuery] int skip = 0, [FromQuery] int take = 50)
    {
        if (skip < 0 || take is < 1 or > 100)
            return Failure(new ServiceFailure(ServiceError.InvalidInput, "Skip must be non-negative and take must be between 1 and 100."));
        var admin = User.IsInRole("ADMIN");
        var gifts = await service.List(admin, skip, take, ct);
        var responses = gifts.Select(gift => admin ? (EgiftResponse)gift : gift.ToCatalog()).ToList();
        return Success(responses, "eGifts retrieved.");
    }

    [HttpGet("{publicId}")]
    [ProducesResponseType<ApiResponse<EgiftResponse>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status401Unauthorized, StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<EgiftResponse>>> Get(string publicId, CancellationToken ct)
    {
        var admin = User.IsInRole("ADMIN");
        var gift = await service.Get(publicId, admin, ct);
        return gift is null
            ? Failure(new ServiceFailure(ServiceError.NotFound, "eGift not found."))
            : Success<EgiftResponse>(admin ? gift : gift.ToCatalog(), "eGift retrieved.");
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    [ProducesResponseType<ApiResponse<AdminEgiftResponse>>(StatusCodes.Status201Created)]
    [ApiErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status415UnsupportedMediaType)]
    public async Task<ActionResult<ApiResponse<AdminEgiftResponse>>> Create(CreateEgiftRequest request, CancellationToken ct)
    {
        var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var result = await service.Create(request, subject, ct);
        if (!result.Succeeded) return Failure(result.Failure);

        return CreatedResponse(nameof(Get), new { publicId = result.Value.PublicId }, result.Value, "eGift created.");
    }

    [HttpPut("{publicId}")]
    [Authorize(Roles = "ADMIN")]
    [ProducesResponseType<ApiResponse<AdminEgiftResponse>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict, StatusCodes.Status415UnsupportedMediaType)]
    public async Task<ActionResult<ApiResponse<AdminEgiftResponse>>> Update(string publicId, UpdateEgiftRequest request, CancellationToken ct) =>
        Respond(await service.Update(publicId, request, ct), "eGift updated.");
}

