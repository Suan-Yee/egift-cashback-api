using EGift.Api.Contracts;
using EGift.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthService service) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var result = await service.Register(request);
        return result.Succeeded ? StatusCode(201, result.Value) : result.Failure.ToActionResult(this);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request) =>
        TokenResult(await service.Login(request));

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshRequest request) =>
        TokenResult(await service.Refresh(request));

    private IActionResult TokenResult(ServiceResult<TokenResponse> result)
    {
        if (!result.Succeeded) return result.Failure.ToActionResult(this);

        Response.Headers.CacheControl = "no-store";
        return Ok(result.Value);
    }
}
