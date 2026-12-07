using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentManagerment.Models.Api;
using StudentManagerment.Services;

namespace StudentManagerment.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
public sealed class AdminUsersApiController(IAccountService accounts) : ControllerBase
{
    [HttpGet]
    public IActionResult Index()
    {
        var users = accounts.GetUsers().Select(user => new
        {
            user.Id,
            user.Email,
            user.DisplayName,
            user.Role,
            user.StudentId,
            user.InstructorId
        });
        return Ok(users);
    }

    [HttpPost]
    public IActionResult Create(CreateUserRequest request)
    {
        try
        {
            var user = accounts.CreateUser(
                request.DisplayName,
                request.Email,
                request.Password,
                request.Role,
                request.StudentId,
                request.InstructorId);
            return StatusCode(StatusCodes.Status201Created, new
            {
                user.Id,
                user.Email,
                user.DisplayName,
                user.Role,
                user.StudentId,
                user.InstructorId
            });
        }
        catch (AccountRuleException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }
}
