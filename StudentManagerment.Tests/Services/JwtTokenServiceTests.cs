using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using StudentManagerment.Models;
using StudentManagerment.Services;
using StudentManagerment.Tests.Helpers;

namespace StudentManagerment.Tests.Services;

public sealed class JwtTokenServiceTests
{
    [Fact]
    public void CreateToken_ProducesValidSignedJwtWithExpectedClaims()
    {
        var options = new JwtTokenOptions(
            TestSchoolWebAppFactory.DefaultSigningKey,
            "TestIssuer",
            "TestAudience",
            60);
        var service = new JwtTokenService(options);
        var user = new User
        {
            Id = 42,
            Email = "student42@example.com",
            DisplayName = "Student 42",
            Role = AccountRole.Student
        };

        var result = service.CreateToken(user);

        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.Equal(user, result.User);
        Assert.True(result.ExpiresAtUtc > DateTime.UtcNow.AddMinutes(55));

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var validationParams = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "TestIssuer",
            ValidateAudience = true,
            ValidAudience = "TestAudience",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
            ValidateLifetime = true,
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };

        var principal = handler.ValidateToken(result.AccessToken, validationParams, out var securityToken);
        Assert.IsType<JwtSecurityToken>(securityToken);
        Assert.Equal("42", principal.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal("Student 42", principal.Identity?.Name);
        Assert.Equal("student42@example.com", principal.FindFirstValue(ClaimTypes.Email));
        Assert.True(principal.IsInRole(AccountRole.Student));
    }

    [Fact]
    public void CreatePrincipal_BuildsAuthenticatedApplicationPrincipal()
    {
        var service = new JwtTokenService(new JwtTokenOptions(
            TestSchoolWebAppFactory.DefaultSigningKey,
            "TestIssuer",
            "TestAudience",
            60));
        var user = new User
        {
            Id = 7,
            Email = "admin@example.com",
            DisplayName = "Admin User",
            Role = AccountRole.Admin
        };

        var principal = service.CreatePrincipal(user);

        Assert.True(principal.Identity?.IsAuthenticated);
        Assert.Equal("Admin User", principal.Identity?.Name);
        Assert.True(principal.IsInRole(AccountRole.Admin));
        Assert.Equal("7", principal.FindFirstValue(ClaimTypes.NameIdentifier));
    }
}
