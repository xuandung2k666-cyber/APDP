using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentManagerment.Models;
using StudentManagerment.Services;
using StudentManagerment.ViewModels;

namespace StudentManagerment.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IStudentService _students;
    private readonly ICourseService _courses;
    private readonly IInstructorService _instructors;

    public HomeController(
        ILogger<HomeController> logger,
        IStudentService students,
        ICourseService courses,
        IInstructorService instructors)
    {
        _logger = logger;
        _students = students;
        _courses = courses;
        _instructors = instructors;
    }

    public IActionResult Index()
    {
        if (User.IsInRole(AccountRole.Lecturer)
            || User.IsInRole(AccountRole.Instructor)
            || User.IsInRole("Teacher"))
        {
            return RedirectToAction("Dashboard", "Lecturer");
        }
        if (User.IsInRole(AccountRole.Student))
        {
            return RedirectToAction("Dashboard", "StudentPortal");
        }

        var students = _students.GetAll();
        return View(new SchoolDashboardViewModel
        {
            StudentCount = students.Count,
            CourseCount = _courses.GetAll().Count,
            InstructorCount = _instructors.GetAll().Count,
            EnrollmentCount = students.Count(student => student.CourseId.HasValue)
        });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [AllowAnonymous]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
