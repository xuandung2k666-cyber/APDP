using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using StudentManagerment.Data;
using StudentManagerment.Models;
using StudentManagerment.Services;
using StudentManagerment.ViewModels;

namespace StudentManagerment.Controllers;

[Authorize]
public sealed class StudentsController(
    IStudentService students,
    ICourseService courses,
    IAccountService accounts,
    CsvSchoolData data) : Controller
{
    [Authorize(Roles = "Admin,Lecturer,Instructor,Teacher")]
    public IActionResult Index()
    {
        IEnumerable<Student> allStudents = students.GetAll();
        var courseNames = courses.GetAll().ToDictionary(course => course.Id, course => course.Name);

        HashSet<int>? lecturerCourseIds = null;
        if (!User.IsInRole(AccountRole.Admin)
            && (User.IsInRole(AccountRole.Lecturer)
                || User.IsInRole(AccountRole.Instructor)
                || User.IsInRole("Teacher")))
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var instructorId = int.TryParse(claim, out var userId)
                ? accounts.EnsureInstructorProfile(userId)?.Id
                : null;
            lecturerCourseIds = instructorId.HasValue
                ? courses.GetAll()
                    .Where(course => course.InstructorId == instructorId.Value)
                    .Select(course => course.Id)
                    .ToHashSet()
                : [];

            allStudents = allStudents
                .Where(student => data.Enrollments.Any(item =>
                    item.StudentId == student.Id && lecturerCourseIds.Contains(item.CourseId)))
                .ToList();
        }

        var model = allStudents.OrderBy(student => student.StudentCode).Select(student =>
        {
            var enrolledCourseNames = data.Enrollments
                .Where(item => item.StudentId == student.Id &&
                    (lecturerCourseIds is null || lecturerCourseIds.Contains(item.CourseId)))
                .Select(item => courseNames.GetValueOrDefault(item.CourseId))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct()
                .ToList();

            var displayCourseName = enrolledCourseNames.Count > 0
                ? string.Join(", ", enrolledCourseNames)
                : student.CourseId is int courseId && courseNames.TryGetValue(courseId, out var name)
                    ? name
                    : "Chưa đăng ký";

            return new StudentListItemViewModel
            {
                Id = student.Id,
                StudentCode = student.StudentCode,
                FullName = student.FullName,
                Email = student.Email,
                DateOfBirth = student.DateOfBirth,
                CourseName = displayCourseName
            };
        });
        return View(model);
    }

    [Authorize(Roles = AccountRole.Student)]
    public IActionResult MyProfile()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var userId))
        {
            return Forbid();
        }

        var account = accounts.GetUsers().FirstOrDefault(user => user.Id == userId);
        var student = account is null
            ? null
            : accounts.EnsureStudentProfile(account.Id);
        if (account is null || student is null)
        {
            return View("MyProfile", null);
        }

        var courseNames = data.Enrollments
            .Where(item => item.StudentId == student.Id)
            .Select(item => courses.GetById(item.CourseId)?.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct()
            .ToList();
        var courseName = courseNames.Count == 0
            ? "Chưa đăng ký"
            : string.Join(", ", courseNames);

        return View("MyProfile", new StudentListItemViewModel
        {
            Id = student.Id,
            StudentCode = student.StudentCode,
            FullName = student.FullName,
            Email = student.Email,
            DateOfBirth = student.DateOfBirth,
            CourseName = courseName
        });
    }

    [Authorize(Roles = AccountRole.Student)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateMyProfile(string fullName, string email, DateTime dateOfBirth)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var userId))
        {
            return Forbid();
        }

        var account = accounts.GetUsers().FirstOrDefault(user => user.Id == userId);
        var student = account is null
            ? null
            : accounts.EnsureStudentProfile(account.Id);
        if (account is null || student is null)
        {
            TempData["Error"] = "Không tìm thấy hồ sơ sinh viên.";
            return RedirectToAction(nameof(MyProfile));
        }

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
        {
            TempData["Error"] = "Họ tên và email không được để trống.";
            return RedirectToAction(nameof(MyProfile));
        }

        student.FullName = fullName.Trim();
        student.Email = email.Trim();
        student.DateOfBirth = dateOfBirth;
        try
        {
            students.Update(student);
            accounts.UpdateUser(
                account.Id,
                fullName.Trim(),
                email.Trim(),
                account.Role,
                student.Id,
                null);
            TempData["Success"] = "Đã cập nhật hồ sơ.";
        }
        catch (SchoolRuleException exception)
        {
            TempData["Error"] = exception.Message;
        }
        catch (AccountRuleException exception)
        {
            TempData["Error"] = exception.Message;
        }
        return RedirectToAction(nameof(MyProfile));
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return View("Form", PopulateCourses(new StudentFormViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public IActionResult Create(StudentFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", PopulateCourses(model));
        }

        try
        {
            students.Create(ToStudent(model));
            TempData["Success"] = "Đã thêm sinh viên.";
            return RedirectToAction(nameof(Index));
        }
        catch (SchoolRuleException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Form", PopulateCourses(model));
        }
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Edit(int id)
    {
        var student = students.GetById(id);
        if (student is null)
        {
            return NotFound();
        }

        var model = new StudentFormViewModel
        {
            Id = student.Id,
            StudentCode = student.StudentCode,
            FullName = student.FullName,
            Email = student.Email,
            DateOfBirth = student.DateOfBirth,
            CourseId = student.CourseId
        };
        return View("Form", PopulateCourses(model));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public IActionResult Edit(int id, StudentFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View("Form", PopulateCourses(model));
        }

        try
        {
            students.Update(ToStudent(model));
            TempData["Success"] = "Đã cập nhật sinh viên.";
            return RedirectToAction(nameof(Index));
        }
        catch (SchoolRuleException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Form", PopulateCourses(model));
        }
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        var student = students.GetById(id);
        return student is null ? NotFound() : View(student);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public IActionResult DeleteConfirmed(int id)
    {
        try
        {
            students.Delete(id);
            TempData["Success"] = "Đã xóa sinh viên.";
        }
        catch (SchoolRuleException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private StudentFormViewModel PopulateCourses(StudentFormViewModel model)
    {
        model.Courses = courses.GetAll()
            .OrderBy(course => course.Name)
            .Select(course => new SelectListItem(course.Name, course.Id.ToString()))
            .ToList();
        return model;
    }

    private static Student ToStudent(StudentFormViewModel model) => new()
    {
        Id = model.Id,
        StudentCode = model.StudentCode.Trim(),
        FullName = model.FullName.Trim(),
        Email = model.Email.Trim(),
        DateOfBirth = model.DateOfBirth.Date,
        CourseId = model.CourseId
    };
}
