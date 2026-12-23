using System.ComponentModel.DataAnnotations;
using EGift.Api.Validation;

namespace EGift.Api.Contracts;

public sealed record RegisterRequest(
    [Required, StringLength(100)] string Name,
    [Required, InternationalPhone] string Phone,
    [Required, StringLength(128, MinimumLength = 8)] string Password
);
public sealed record LoginRequest([Required, InternationalPhone] string Phone, [Required, StringLength(128)] string Password);
public sealed record RegisterResponse(string PublicId);
public sealed record TokenResponse(string AccessToken, int ExpiresIn);
