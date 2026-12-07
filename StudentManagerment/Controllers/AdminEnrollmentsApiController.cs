using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentManagerment.Models;
using StudentManagerment.Models.Api;
using StudentManagerment.Services;

namespace StudentManagerment.Controllers;

[ApiController]
[Route("api/admin/enrollments")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = AccountRole.Admin)]
public sealed class AdminEnrollmentsApiController(
    IStudentService students,
    ICourseService courses) : ControllerBase
{
    [HttpGet]
    public IActionResult Index()
    {
        var courseNames = courses.GetAll().ToDictionary(course => course.Id, course => course.Name);
        var result = students.GetAll().Select(student => new
        {
            student.Id,
            student.StudentCode,
            student.FullName,
            student.CourseId,
            CourseName = student.CourseId is int courseId
                ? courseNames.GetValueOrDefault(courseId)
                : null
        });
        return Ok(result);
    }

    [HttpPost]
    public IActionResult Save(EnrollmentRequest request)
    {
        var student = students.GetById(request.StudentId);
        if (student is null)
        {
            return NotFound(new { message = "Sinh viên không tồn tại." });
        }

        try
        {
            student.CourseId = request.CourseId;
            students.Update(student);
            return Ok(new { student.Id, student.StudentCode, student.FullName, student.CourseId });
        }
        catch (SchoolRuleException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }
}
