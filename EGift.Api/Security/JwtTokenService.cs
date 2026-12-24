using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EGift.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace EGift.Api.Security;

public sealed class JwtTokenService(IConfiguration configuration)
{
    internal const int AccessTokenLifetimeSeconds = 15 * 60;

    public string CreateAccessToken(User user)
    {
        var issuer = configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer is required.");
        var audience = configuration["Jwt:Audience"] ?? throw new InvalidOperationException("Jwt:Audience is required.");
        var secret = configuration["Jwt:SigningKey"] ?? throw new InvalidOperationException("Jwt:SigningKey is required.");
        var keyBytes = Convert.FromBase64String(secret);
        if (keyBytes.Length < 32) throw new InvalidOperationException("Jwt:SigningKey must decode to at least 32 bytes.");
        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, user.PublicId),
            new(ClaimTypes.Role, EnumText.Format(user.Role)),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())

        ];
        var credentials = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256);
        var now = DateTime.UtcNow;
        var jwt = new JwtSecurityToken(issuer, audience, claims, now, now.AddSeconds(AccessTokenLifetimeSeconds), credentials);
        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }
}
