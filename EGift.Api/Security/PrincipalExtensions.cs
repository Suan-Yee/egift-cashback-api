using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace EGift.Api.Security;

internal static class PrincipalExtensions
{
    internal static string? SubjectId(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
}
