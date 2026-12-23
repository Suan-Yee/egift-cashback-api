namespace EGift.Api.Services;

// Internal application result. The controller sends the refresh token only as a cookie.
public sealed record AuthTokens(string AccessToken, string RefreshToken, int ExpiresIn, DateTime RefreshExpiresAt);
