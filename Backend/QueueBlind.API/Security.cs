using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using QueueBlind.Infrastructure;

namespace QueueBlind.API;

public class TokenService(IConfiguration config)
{
    public string Issue(ApplicationUser user, IList<string> roles)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.Id), new(ClaimTypes.Name, user.UserName ?? ""),
            new("displayName", user.DisplayName) };
        if (user.OrganizationId.HasValue) claims.Add(new("org", user.OrganizationId.ToString()!));
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var token = new JwtSecurityToken("QueueBlind", "QueueBlind", claims, expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
public static class PrincipalExtensions
{
    public static string UserId(this ClaimsPrincipal p) => p.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    public static Guid? Organization(this ClaimsPrincipal p) => Guid.TryParse(p.FindFirstValue("org"), out var id) ? id : null;
}
