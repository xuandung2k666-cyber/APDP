using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentManagerment.Models.Api;
using StudentManagerment.Services;

namespace StudentManagerment.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthApiController(IAccountService accounts) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    public IActionResult Register(RegisterRequest request)
    {
        try
        {
            var user = accounts.RegisterStudent(request.DisplayName, request.Email, request.Password, request.DateOfBirth);
            return StatusCode(StatusCodes.Status201Created, new
            {
                user.Id,
                user.Email,
                user.DisplayName,
                user.Role
            });
        }
        catch (AccountRuleException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public IActionResult Login(LoginRequest request)
    {
        try
        {
            var result = accounts.Login(request.Email, request.Password);
            return Ok(new TokenResponse(
                result.AccessToken,
                "Bearer",
                result.ExpiresAtUtc,
                result.User.Id,
                result.User.Email,
                result.User.DisplayName,
                result.User.Role));
        }
        catch (AccountRuleException exception)
        {
            return Unauthorized(new { message = exception.Message });
        }
    }

    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(id, out var userId))
        {
            return Unauthorized();
        }

        return Ok(new CurrentUserResponse(
            userId,
            User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            User.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            User.FindFirstValue(ClaimTypes.Role) ?? string.Empty));
    }

    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [HttpPost("change-password")]
    public IActionResult ChangePassword(ChangePasswordRequest request)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(id, out var userId))
        {
            return Unauthorized();
        }

        try
        {
            accounts.ChangePassword(userId, request.CurrentPassword, request.NewPassword);
            return Ok(new { message = "Đổi mật khẩu thành công." });
        }
        catch (AccountRuleException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }
}
