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
public sealed class CoursesController(
    ICourseService courses,
    IInstructorService instructors,
    IAccountService accounts,
    CsvSchoolData data) : Controller
{
    public IActionResult Index(int? instructorId = null)
    {
        if (User.IsInRole(AccountRole.Admin))
        {
            accounts.EnsureAllLecturerProfiles();
        }

        var allCourses = courses.GetAll();
        var currentStudentCourseIds = new HashSet<int>();
        if (User.IsInRole(AccountRole.Student))
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var account = int.TryParse(claim, out var userId)
                ? accounts.GetUsers().FirstOrDefault(user => user.Id == userId)
                : null;
            var student = account is null
                ? null
                : accounts.EnsureStudentProfile(account.Id);
            if (student is not null)
            {
                currentStudentCourseIds = data.Enrollments
                    .Where(item => item.StudentId == student.Id)
                    .Select(item => item.CourseId)
                    .ToHashSet();
            }
        }
        if (User.IsInRole(AccountRole.Lecturer) || User.IsInRole("Instructor") || User.IsInRole("Teacher"))
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var currentInstructorId = int.TryParse(claim, out var userId)
                ? accounts.EnsureInstructorProfile(userId)?.Id
                : null;
            allCourses = currentInstructorId.HasValue
                ? allCourses.Where(course => course.InstructorId == currentInstructorId.Value).ToList()
                : [];
        }

        var allInstructors = instructors.GetAll();
        var instructorLookup = allInstructors.ToDictionary(item => item.Id, item => item);
        var enrolledCounts = data.Enrollments
            .GroupBy(item => item.CourseId)
            .ToDictionary(group => group.Key, group => group.Count());

        if (User.IsInRole(AccountRole.Admin))
        {
            ViewBag.AllCourses = allCourses
                .OrderBy(course => course.CourseCode)
                .Select(course => new SelectListItem(
                    $"{course.CourseCode} - {course.Name}",
                    course.Id.ToString()))
                .ToList();
            ViewBag.AllInstructors = allInstructors
                .OrderBy(item => item.FullName)
                .Select(item => new SelectListItem(
                    $"{item.FullName} ({item.Email})",
                    item.Id.ToString(),
                    instructorId.HasValue && item.Id == instructorId.Value))
                .ToList();
        }

        var model = allCourses.OrderBy(course => course.CourseCode).Select(course =>
        {
            instructorLookup.TryGetValue(course.InstructorId, out var instructor);
            return new CourseListItemViewModel
            {
                Id = course.Id,
                CourseCode = course.CourseCode,
                Name = course.Name,
                InstructorId = course.InstructorId,
                InstructorName = instructor?.FullName ?? "Chưa phân công",
                InstructorEmail = instructor?.Email ?? string.Empty,
                Capacity = course.Capacity,
                Enrolled = enrolledCounts.GetValueOrDefault(course.Id),
                IsJoined = currentStudentCourseIds.Contains(course.Id)
            };
        });
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public IActionResult AssignInstructor(int courseId, int instructorId, string? returnUrl = null)
    {
        accounts.EnsureAllLecturerProfiles();
        var course = courses.GetById(courseId);
        if (course is null)
        {
            TempData["Error"] = "Không tìm thấy khóa học cần phân công.";
            return RedirectBackOrIndex(returnUrl);
        }

        var instructor = instructors.GetById(instructorId);
        if (instructor is null)
        {
            TempData["Error"] = "Vui lòng chọn giảng viên hợp lệ.";
            return RedirectBackOrIndex(returnUrl);
        }

        try
        {
            course.InstructorId = instructor.Id;
            courses.Update(course);
            TempData["Success"] = $"Đã phân công giảng viên {instructor.FullName} phụ trách khóa học {course.CourseCode} - {course.Name}.";
        }
        catch (SchoolRuleException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectBackOrIndex(returnUrl);
    }

    [Authorize(Roles = AccountRole.Student)]
    [HttpGet]
    public IActionResult MyCourses()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var account = int.TryParse(claim, out var userId)
            ? accounts.GetUsers().FirstOrDefault(user => user.Id == userId)
            : null;
        var student = account is null
            ? null
            : accounts.EnsureStudentProfile(account.Id);

        var joinedCourseIds = student is null
            ? new HashSet<int>()
            : data.Enrollments
                .Where(item => item.StudentId == student.Id)
                .Select(item => item.CourseId)
                .ToHashSet();
        var allCourses = courses.GetAll()
            .Where(course => joinedCourseIds.Contains(course.Id))
            .ToList();
        var instructorNames = instructors.GetAll().ToDictionary(item => item.Id, item => item.FullName);
        var enrolledCounts = data.Enrollments
            .GroupBy(item => item.CourseId)
            .ToDictionary(group => group.Key, group => group.Count());
        var model = allCourses.OrderBy(course => course.CourseCode).Select(course => new CourseListItemViewModel
        {
            Id = course.Id,
            CourseCode = course.CourseCode,
            Name = course.Name,
            InstructorName = instructorNames.GetValueOrDefault(course.InstructorId, "Không xác định"),
            Capacity = course.Capacity,
            Enrolled = enrolledCounts.GetValueOrDefault(course.Id),
            IsJoined = true
        });
        ViewData["Title"] = "Khóa học của tôi";
        return View("MyCourses", model);
    }

    [Authorize(Roles = AccountRole.Student)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Join(int id)
    {
        var course = courses.GetById(id);
        if (course is null)
        {
            return NotFound();
        }

        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var account = int.TryParse(claim, out var userId)
            ? accounts.GetUsers().FirstOrDefault(user => user.Id == userId)
            : null;
        var student = account is null
            ? null
            : accounts.EnsureStudentProfile(account.Id);

        if (student is null)
        {
            TempData["Error"] = "Tài khoản chưa được liên kết với hồ sơ sinh viên.";
            return RedirectToAction(nameof(Index));
        }

        var alreadyJoined = data.Enrollments.Any(item =>
            item.StudentId == student.Id && item.CourseId == course.Id);
        var enrolledCount = data.Enrollments.Count(item => item.CourseId == course.Id);
        if (!alreadyJoined && enrolledCount >= course.Capacity)
        {
            TempData["Error"] = "Khóa học đã đủ sĩ số.";
            return RedirectToAction(nameof(Index));
        }

        if (!alreadyJoined)
        {
            lock (data.SyncRoot)
            {
                data.Enrollments.Add(new Enrollment
                {
                    StudentId = student.Id,
                    CourseId = course.Id
                });
                data.SaveEnrollments(data.Enrollments);
            }
            TempData["Success"] = $"Đã tham gia khóa học {course.Name}.";
        }
        else
        {
            TempData["Success"] = $"Bạn đã tham gia khóa học {course.Name}.";
        }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AccountRole.Student)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Leave(int id)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var account = int.TryParse(claim, out var userId)
            ? accounts.GetUsers().FirstOrDefault(user => user.Id == userId)
            : null;
        var student = account is null
            ? null
            : accounts.EnsureStudentProfile(account.Id);

        if (student is null)
        {
            TempData["Error"] = "Tài khoản chưa được liên kết với hồ sơ sinh viên.";
            return RedirectToAction(nameof(Index));
        }

        var enrollment = data.Enrollments.FirstOrDefault(item =>
            item.StudentId == student.Id && item.CourseId == id);
        if (enrollment is not null)
        {
            lock (data.SyncRoot)
            {
                data.Enrollments.Remove(enrollment);
                data.SaveEnrollments(data.Enrollments);
            }
            TempData["Success"] = "Đã rời khỏi khóa học.";
        }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return View("Form", PopulateInstructors(new CourseFormViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public IActionResult Create(CourseFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", PopulateInstructors(model));
        }

        try
        {
            courses.Create(ToCourse(model));
            TempData["Success"] = "Đã thêm khóa học.";
            return RedirectToAction(nameof(Index));
        }
        catch (SchoolRuleException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Form", PopulateInstructors(model));
        }
    }

    [Authorize(Roles = "Admin,Lecturer,Instructor,Teacher")]
    public IActionResult Edit(int id)
    {
        var course = courses.GetById(id);
        if (course is null)
        {
            return NotFound();
        }
        if (!User.IsInRole(AccountRole.Admin) && !IsOwnedCourse(course))
        {
            return Forbid();
        }

        var model = new CourseFormViewModel
        {
            Id = course.Id,
            CourseCode = course.CourseCode,
            Name = course.Name,
            InstructorId = course.InstructorId,
            Capacity = course.Capacity
        };
        return View("Form", PopulateInstructors(model));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Lecturer,Instructor,Teacher")]
    public IActionResult Edit(int id, CourseFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }
        var existing = courses.GetById(id);
        if (existing is null)
        {
            return NotFound();
        }
        if (!User.IsInRole(AccountRole.Admin) && !IsOwnedCourse(existing))
        {
            return Forbid();
        }
        if (!User.IsInRole(AccountRole.Admin))
        {
            model.InstructorId = existing.InstructorId;
        }

        if (!ModelState.IsValid)
        {
            return View("Form", PopulateInstructors(model));
        }

        try
        {
            courses.Update(ToCourse(model));
            TempData["Success"] = "Đã cập nhật khóa học.";
            return RedirectToAction(nameof(Index));
        }
        catch (SchoolRuleException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Form", PopulateInstructors(model));
        }
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        var course = courses.GetById(id);
        return course is null ? NotFound() : View(course);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public IActionResult DeleteConfirmed(int id)
    {
        try
        {
            courses.Delete(id);
            TempData["Success"] = "Đã xóa khóa học.";
        }
        catch (SchoolRuleException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private bool IsOwnedCourse(Course course)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var userId))
        {
            return false;
        }
        var instructorId = accounts.EnsureInstructorProfile(userId)?.Id;
        return instructorId.HasValue && course.InstructorId == instructorId.Value;
    }

    private IActionResult RedirectBackOrIndex(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));

    private CourseFormViewModel PopulateInstructors(CourseFormViewModel model)
    {
        accounts.EnsureAllLecturerProfiles();
        model.Instructors = instructors.GetAll()
            .OrderBy(instructor => instructor.FullName)
            .Select(instructor => new SelectListItem($"{instructor.FullName} ({instructor.Email})", instructor.Id.ToString()))
            .ToList();
        return model;
    }

    private static Course ToCourse(CourseFormViewModel model) => new()
    {
        Id = model.Id,
        CourseCode = model.CourseCode.Trim(),
        Name = model.Name.Trim(),
        InstructorId = model.InstructorId,
        Capacity = model.Capacity
    };
}
