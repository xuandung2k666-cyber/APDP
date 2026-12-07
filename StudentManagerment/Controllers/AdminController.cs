using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
using System.Globalization;
using System.IO.Compression;
using StudentManagerment.Data;
using StudentManagerment.Models;
using StudentManagerment.Services;
using StudentManagerment.ViewModels;

namespace StudentManagerment.Controllers;

[Authorize(Roles = AccountRole.Admin)]
public sealed class AdminController(
    IAccountService accounts,
    IStudentService students,
    IInstructorService instructors,
    ICourseService courses,
    CsvSchoolData data,
    IWebHostEnvironment environment) : Controller
{
    [HttpGet]
    public IActionResult Users()
    {
        accounts.EnsureAllLecturerProfiles();
        ViewBag.StudentLabels = students.GetAll().ToDictionary(
            student => student.Id,
            student => $"{student.StudentCode} - {student.FullName}");
        ViewBag.InstructorLabels = instructors.GetAll().ToDictionary(
            instructor => instructor.Id,
            instructor => $"{instructor.FullName} ({instructor.Email})");
        return View(accounts.GetUsers().OrderBy(user => user.Id));
    }

    [HttpGet]
    public IActionResult CreateUser()
    {
        return View("UserForm", PopulateChoices(new AdminUserFormViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CreateUser(AdminUserFormViewModel model)
    {
        if (model.Role is not AccountRole.Student and not AccountRole.Lecturer)
        {
            ModelState.AddModelError(nameof(model.Role), "Chỉ có thể tạo vai trò Student hoặc Lecturer.");
        }

        if (model.Role == AccountRole.Student && model.InstructorId.HasValue)
        {
            ModelState.AddModelError(nameof(model.InstructorId), "Tài khoản Student không liên kết hồ sơ Teacher.");
        }

        if (model.Role == AccountRole.Lecturer && model.StudentId.HasValue)
        {
            ModelState.AddModelError(nameof(model.StudentId), "Tài khoản Lecturer không liên kết hồ sơ Student.");
        }

        if (!ModelState.IsValid)
        {
            return View("UserForm", PopulateChoices(model));
        }

        try
        {
            accounts.CreateUser(
                model.DisplayName,
                model.Email,
                model.Password,
                model.Role,
                model.StudentId,
                model.InstructorId);
            TempData["Success"] = "Đã tạo tài khoản.";
            return RedirectToAction(nameof(Users));
        }
        catch (AccountRuleException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("UserForm", PopulateChoices(model));
        }
    }

    [HttpGet]
    public IActionResult EditUser(int id)
    {
        var user = accounts.GetUser(id);
        if (user is null)
        {
            return NotFound();
        }

        var model = new AdminUserEditViewModel
        {
            Id = user.Id,
            DisplayName = user.DisplayName,
            Email = user.Email,
            Role = user.Role,
            StudentId = user.StudentId,
            InstructorId = user.InstructorId
        };
        return View("EditUser", PopulateEditChoices(model));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult EditUser(AdminUserEditViewModel model)
    {
        var currentUser = accounts.GetUser(model.Id);
        if (currentUser is null)
        {
            return NotFound();
        }

        var currentUserId = int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var parsedId) ? parsedId : 0;

        if (currentUserId == model.Id && model.Role != AccountRole.Admin)
        {
            ModelState.AddModelError(nameof(model.Role), "Không thể bỏ vai trò quản trị khỏi tài khoản hiện tại.");
        }

        if (model.Role == AccountRole.Student && model.InstructorId.HasValue)
        {
            ModelState.AddModelError(nameof(model.InstructorId), "Tài khoản Student không liên kết hồ sơ Lecturer.");
        }
        if (model.Role == AccountRole.Lecturer && model.StudentId.HasValue)
        {
            ModelState.AddModelError(nameof(model.StudentId), "Tài khoản Lecturer không liên kết hồ sơ Student.");
        }
        if (!ModelState.IsValid)
        {
            return View("EditUser", PopulateEditChoices(model));
        }

        try
        {
            accounts.UpdateUser(
                model.Id,
                model.DisplayName,
                model.Email,
                model.Role,
                model.StudentId,
                model.InstructorId);
            TempData["Success"] = "Đã cập nhật tài khoản.";
            return RedirectToAction(nameof(Users));
        }
        catch (AccountRuleException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("EditUser", PopulateEditChoices(model));
        }
    }

    [HttpGet]
    public IActionResult ResetPassword(int id)
    {
        var user = accounts.GetUser(id);
        if (user is null)
        {
            return NotFound();
        }

        return View(new AdminResetPasswordViewModel
        {
            Id = user.Id,
            DisplayName = user.DisplayName,
            Email = user.Email
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ResetPassword(AdminResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var user = accounts.GetUser(model.Id);
            if (user is not null)
            {
                model.DisplayName = user.DisplayName;
                model.Email = user.Email;
            }
            return View(model);
        }

        try
        {
            accounts.ResetPassword(model.Id, model.NewPassword);
            TempData["Success"] = "Đã đặt lại mật khẩu tài khoản.";
            return RedirectToAction(nameof(Users));
        }
        catch (AccountRuleException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteUser(int id)
    {
        var currentUserId = int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var parsedId) ? parsedId : 0;

        if (currentUserId == id)
        {
            TempData["Error"] = "Không thể xóa tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Users));
        }

        try
        {
            accounts.DeleteUser(id);
            TempData["Success"] = "Đã xóa tài khoản.";
        }
        catch (AccountRuleException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    public IActionResult Grades()
    {
        var courseNames = courses.GetAll().ToDictionary(course => course.Id, course => course);
        var gradeLookup = data.Grades.ToDictionary(
            grade => (grade.StudentId, grade.CourseId),
            grade => grade);
        var model = new GradePageViewModel
        {
            Rows = students.GetAll()
                .Where(student => student.CourseId.HasValue)
                .Join(
                    courseNames,
                    student => student.CourseId!.Value,
                    course => course.Key,
                    (student, course) =>
                    {
                        gradeLookup.TryGetValue((student.Id, course.Key), out var grade);
                        return new GradeRowViewModel
                        {
                            StudentId = student.Id,
                            CourseId = course.Key,
                            StudentCode = student.StudentCode,
                            StudentName = student.FullName,
                            CourseCode = course.Value.CourseCode,
                            CourseName = course.Value.Name,
                            MidtermScore = grade?.MidtermScore ?? 0,
                            FinalScore = grade?.FinalScore ?? 0
                        };
                    })
                .OrderBy(row => row.CourseCode)
                .ThenBy(row => row.StudentCode)
                .ToList()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Grades(GradePageViewModel model)
    {
        foreach (var row in model.Rows)
        {
            if (row.MidtermScore is < 0 or > 10 || row.FinalScore is < 0 or > 10)
            {
                TempData["Error"] = "Điểm phải nằm trong khoảng từ 0 đến 10.";
                return RedirectToAction(nameof(Grades));
            }
        }

        lock (data.SyncRoot)
        {
            var updated = model.Rows.Select(row => new Grade
            {
                StudentId = row.StudentId,
                CourseId = row.CourseId,
                MidtermScore = row.MidtermScore,
                FinalScore = row.FinalScore
            }).ToList();
            data.SaveGrades(updated);
            data.Grades = updated;
        }

        TempData["Success"] = "Đã lưu bảng điểm.";
        return RedirectToAction(nameof(Grades));
    }

    [HttpGet]
    public IActionResult CsvImport() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CsvImport(IFormFile? file, string type)
    {
        if (file is null || file.Length == 0)
        {
            TempData["Error"] = "Vui lòng chọn tệp CSV.";
            return RedirectToAction(nameof(CsvImport));
        }

        var tempPath = Path.Combine(Path.GetTempPath(), $"educore-{Guid.NewGuid():N}.csv");
        try
        {
            using (var stream = System.IO.File.Create(tempPath))
            {
                file.CopyTo(stream);
            }

            var records = CsvFile.Read(tempPath);
            if (records.Count < 2)
            {
                TempData["Error"] = "Tệp CSV không có dữ liệu.";
                return RedirectToAction(nameof(CsvImport));
            }

            var count = 0;
            if (type == "students")
            {
                foreach (var row in records.Skip(1))
                {
                    if (row.Length != 6) continue;
                    students.Create(new Student
                    {
                        StudentCode = row[1].Trim(),
                        FullName = row[2].Trim(),
                        Email = row[3].Trim(),
                        DateOfBirth = DateTime.ParseExact(row[4], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                        CourseId = string.IsNullOrWhiteSpace(row[5])
                            ? null
                            : int.Parse(row[5], CultureInfo.InvariantCulture)
                    });
                    count++;
                }
            }
            else if (type == "courses")
            {
                foreach (var row in records.Skip(1))
                {
                    if (row.Length != 5) continue;
                    courses.Create(new Course
                    {
                        CourseCode = row[1].Trim(),
                        Name = row[2].Trim(),
                        InstructorId = int.Parse(row[3], CultureInfo.InvariantCulture),
                        Capacity = int.Parse(row[4], CultureInfo.InvariantCulture)
                    });
                    count++;
                }
            }
            else if (type == "instructors")
            {
                foreach (var row in records.Skip(1))
                {
                    if (row.Length != 4) continue;
                    instructors.Create(new Instructor
                    {
                        FullName = row[1].Trim(),
                        Email = row[2].Trim(),
                        Department = row[3].Trim()
                    });
                    count++;
                }
            }
            else
            {
                TempData["Error"] = "Loại dữ liệu không hợp lệ.";
                return RedirectToAction(nameof(CsvImport));
            }

            TempData["Success"] = $"Đã nhập {count} bản ghi.";
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException or SchoolRuleException)
        {
            TempData["Error"] = exception is SchoolRuleException rule
                ? rule.Message
                : "Dữ liệu CSV không đúng định dạng.";
        }
        finally
        {
            if (System.IO.File.Exists(tempPath))
            {
                System.IO.File.Delete(tempPath);
            }
        }

        return RedirectToAction(nameof(CsvImport));
    }

    [HttpGet]
    public IActionResult ExportCsv(string type)
    {
        var fileName = type switch
        {
            "students" => "students.csv",
            "courses" => "courses.csv",
            "instructors" => "instructors.csv",
            "users" => "users.csv",
            "grades" => "grades.csv",
            _ => null
        };
        if (fileName is null)
        {
            return BadRequest();
        }

        var path = Path.Combine(environment.ContentRootPath, "App_Data", fileName);
        return !System.IO.File.Exists(path)
            ? NotFound()
            : PhysicalFile(path, "text/csv", fileName);
    }

    [HttpGet]
    public IActionResult ApiGuide() => View();

    [HttpGet]
    public IActionResult Subjects() => RedirectToAction("Index", "Courses");

    [HttpGet]
    public IActionResult Departments()
    {
        accounts.EnsureAllLecturerProfiles();
        var allInstructors = instructors.GetAll().OrderBy(item => item.FullName).ToList();
        var instructorNames = allInstructors
            .ToDictionary(instructor => instructor.Id, instructor => instructor);
        var rows = courses.GetAll()
            .Select(course => new
            {
                course.Id,
                course.CourseCode,
                course.Name,
                course.InstructorId,
                InstructorName = instructorNames.TryGetValue(course.InstructorId, out var instructor)
                    ? instructor.FullName
                    : "Chưa phân công",
                InstructorEmail = instructorNames.TryGetValue(course.InstructorId, out var assignedInstructor)
                    ? assignedInstructor.Email
                    : string.Empty,
                StudentCount = data.Enrollments.Count(item => item.CourseId == course.Id),
                course.Capacity
            })
            .OrderBy(row => row.CourseCode)
            .ToList();
        ViewBag.DepartmentRows = rows;
        ViewBag.Instructors = allInstructors
            .Select(instructor => new SelectListItem(
                $"{instructor.FullName} ({instructor.Email})",
                instructor.Id.ToString()))
            .ToList();
        return View();
    }

    [HttpGet]
    public IActionResult Registrations() => RedirectToAction("Index", "Enrollments");

    [HttpGet]
    public IActionResult AuditLogs()
    {
        var file = Path.Combine(environment.ContentRootPath, "App_Data", "audit.csv");
        var rows = System.IO.File.Exists(file)
            ? CsvFile.Read(file).Skip(1).Select(row => row.Length >= 4
                ? string.Join(" | ", row)
                : string.Empty).ToList()
            : [];
        ViewBag.AuditRows = rows;
        return View();
    }

    [HttpGet]
    public IActionResult Backups()
    {
        var backupDirectory = Path.Combine(environment.ContentRootPath, "App_Data", "backups");
        Directory.CreateDirectory(backupDirectory);
        ViewBag.Backups = Directory.GetFiles(backupDirectory, "*.zip")
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.CreationTime)
            .ToList();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CreateBackup()
    {
        var dataDirectory = Path.Combine(environment.ContentRootPath, "App_Data");
        var backupDirectory = Path.Combine(dataDirectory, "backups");
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(
            backupDirectory,
            $"backup-{DateTime.Now:yyyyMMdd-HHmmss}.zip");

        using var archive = ZipFile.Open(backupPath, ZipArchiveMode.Create);
        foreach (var file in Directory.GetFiles(dataDirectory, "*", SearchOption.TopDirectoryOnly))
        {
            if (Path.GetExtension(file).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            archive.CreateEntryFromFile(file, Path.GetFileName(file));
        }

        TempData["Success"] = "Đã tạo bản sao lưu dữ liệu.";
        return RedirectToAction(nameof(Backups));
    }

    [HttpGet]
    public IActionResult DownloadBackup(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return BadRequest();
        }

        var backupDirectory = Path.Combine(environment.ContentRootPath, "App_Data", "backups");
        var fullPath = Path.GetFullPath(Path.Combine(backupDirectory, fileName));
        if (!fullPath.StartsWith(Path.GetFullPath(backupDirectory), StringComparison.OrdinalIgnoreCase)
            || !System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }
        return PhysicalFile(fullPath, "application/zip", fileName);
    }

    private AdminUserFormViewModel PopulateChoices(AdminUserFormViewModel model)
    {
        accounts.EnsureAllLecturerProfiles();
        model.Students = students.GetAll()
            .OrderBy(student => student.StudentCode)
            .Select(student => new SelectListItem(
                $"{student.StudentCode} - {student.FullName}",
                student.Id.ToString()))
            .ToList();
        model.Instructors = instructors.GetAll()
            .OrderBy(instructor => instructor.FullName)
            .Select(instructor => new SelectListItem(
                $"{instructor.FullName} ({instructor.Email})",
                instructor.Id.ToString()))
            .ToList();
        return model;
    }

    private AdminUserEditViewModel PopulateEditChoices(AdminUserEditViewModel model)
    {
        accounts.EnsureAllLecturerProfiles();
        model.Students = students.GetAll()
            .OrderBy(student => student.StudentCode)
            .Select(student => new SelectListItem(
                $"{student.StudentCode} - {student.FullName}",
                student.Id.ToString()))
            .ToList();
        model.Instructors = instructors.GetAll()
            .OrderBy(instructor => instructor.FullName)
            .Select(instructor => new SelectListItem(
                $"{instructor.FullName} ({instructor.Email})",
                instructor.Id.ToString()))
            .ToList();
        return model;
    }
}

