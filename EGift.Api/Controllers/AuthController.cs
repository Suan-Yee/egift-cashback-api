using EGift.Api.Contracts;
using EGift.Api.Services;
using EGift.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EGift.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController(IAuthService service) : ApiControllerBase
{
    private const string RefreshCookie = "__Secure-egift-refresh";

    [HttpPost("register")]
    [ProducesResponseType<ApiResponse<RegisterResponse>>(StatusCodes.Status201Created)]
    [ApiErrors(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict, StatusCodes.Status415UnsupportedMediaType)]
    public async Task<ActionResult<ApiResponse<RegisterResponse>>> Register(RegisterRequest request) =>
        Respond(await service.Register(request), "Account registered.", StatusCodes.Status201Created);

    [HttpPost("login")]
    [EnableRateLimiting("login")]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ApiResponse<TokenResponse>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status415UnsupportedMediaType)]
    public async Task<ActionResult<ApiResponse<TokenResponse>>> Login(LoginRequest request) =>
        TokenResult(await service.Login(request), "Signed in.");

    [HttpPost("refresh")]
    [ProducesResponseType<ApiResponse<TokenResponse>>(StatusCodes.Status200OK)]
    [ApiErrors(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status415UnsupportedMediaType)]
    public async Task<ActionResult<ApiResponse<TokenResponse>>> Refresh()
    {
        Response.Headers.CacheControl = "no-store";
        if (!Request.Cookies.TryGetValue(RefreshCookie, out var token) || string.IsNullOrWhiteSpace(token))
            return Failure(new ServiceFailure(ServiceError.Unauthenticated, "The refresh session is missing. Sign in again."));

        var result = await service.Refresh(token);
        if (!result.Succeeded)
            Response.Cookies.Delete(RefreshCookie, CookieOptions());

        return TokenResult(result, "Token refreshed.");
    }

    [HttpPost("logout")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> Logout()
    {
        Response.Headers.CacheControl = "no-store";
        Request.Cookies.TryGetValue(RefreshCookie, out var token);
        await service.Logout(token);
        Response.Cookies.Delete(RefreshCookie, CookieOptions());
        return Success<object>(new { }, "Signed out.");
    }

    private ActionResult<ApiResponse<TokenResponse>> TokenResult(ServiceResult<AuthTokens> result, string message)
    {
        if (!result.Succeeded) return Failure(result.Failure);

        Response.Headers.CacheControl = "no-store";
        var tokens = result.Value;
        var options = CookieOptions();
        options.Expires = new DateTimeOffset(DateTime.SpecifyKind(tokens.RefreshExpiresAt, DateTimeKind.Utc));
        Response.Cookies.Append(RefreshCookie, tokens.RefreshToken, options);
        return Success(new TokenResponse(tokens.AccessToken, tokens.ExpiresIn), message);
    }

    private static CookieOptions CookieOptions() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/api/auth",
        IsEssential = true
    };
}
