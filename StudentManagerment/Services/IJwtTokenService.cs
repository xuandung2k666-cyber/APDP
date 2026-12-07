using System.Security.Claims;
using StudentManagerment.Models;

namespace StudentManagerment.Services;

public interface IJwtTokenService
{
    TokenResult CreateToken(User user);
    ClaimsPrincipal CreatePrincipal(User user);
}
