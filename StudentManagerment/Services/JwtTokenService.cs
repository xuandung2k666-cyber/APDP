using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using StudentManagerment.Models;

namespace StudentManagerment.Services;

public sealed class JwtTokenService(JwtTokenOptions options) : IJwtTokenService
{
    public TokenResult CreateToken(User user)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(options.LifetimeMinutes);
        var claims = CreateClaims(user);
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: credentials);

        return new TokenResult(
            user,
            new JwtSecurityTokenHandler().WriteToken(token),
            expires);
    }

    public ClaimsPrincipal CreatePrincipal(User user)
    {
        var identity = new ClaimsIdentity(
            CreateClaims(user),
            authenticationType: "Application",
            nameType: ClaimTypes.Name,
            roleType: ClaimTypes.Role);
        return new ClaimsPrincipal(identity);
    }

    private static List<Claim> CreateClaims(User user) =>
    [
        new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Name, user.DisplayName),
        new(ClaimTypes.Email, user.Email),
        new(ClaimTypes.Role, user.Role)
    ];
}
