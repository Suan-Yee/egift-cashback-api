using System.ComponentModel.DataAnnotations;

namespace EGift.Api.Contracts;

public sealed record RegisterRequest(
    [Required, StringLength(100)] string Name,
    [Required, StringLength(15), RegularExpression(@"^\+?[0-9]{7,15}$")] string Phone,
    [Required, StringLength(128, MinimumLength = 8)] string Password
);
public sealed record LoginRequest([Required, StringLength(15)] string Phone, [Required, StringLength(128)] string Password);
public sealed record RefreshRequest([Required, StringLength(128)] string RefreshToken);
public sealed record RegisterResponse(string PublicId);
public sealed record TokenResponse(string AccessToken, string RefreshToken, int ExpiresIn, DateTime RefreshExpiresAt);
