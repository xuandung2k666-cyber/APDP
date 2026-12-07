using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentManagerment.Data;
using StudentManagerment.Models;
using StudentManagerment.Services;
using StudentManagerment.ViewModels;

namespace StudentManagerment.Controllers;

[Authorize(Roles = "Lecturer,Instructor,Teacher")]
public sealed class LecturerController(
    IAccountService accounts,
    ICourseService courses,
    IStudentService students,
    CsvSchoolData data) : Controller
{
    [HttpGet]
    public IActionResult Dashboard()
    {
        if (!TryGetInstructorProfile(out var instructor))
        {
            return Forbid();
        }

        var ownedCourses = courses.GetAll()
            .Where(course => course.InstructorId == instructor.Id)
            .OrderBy(course => course.CourseCode)
            .ToList();
        var courseIds = ownedCourses.Select(course => course.Id).ToHashSet();
        var enrolledCounts = data.Enrollments
            .Where(item => courseIds.Contains(item.CourseId))
            .GroupBy(item => item.CourseId)
            .ToDictionary(group => group.Key, group => group.Count());
        var ownedStudentIds = data.Enrollments
            .Where(item => courseIds.Contains(item.CourseId))
            .Select(item => item.StudentId)
            .ToHashSet();
        var ownedStudents = students.GetAll()
            .Where(student => ownedStudentIds.Contains(student.Id))
            .ToList();
        var ownedAssignments = data.Assignments
            .Where(assignment => courseIds.Contains(assignment.CourseId))
            .ToList();
        var assignmentIds = ownedAssignments.Select(assignment => assignment.Id).ToHashSet();
        var submissions = data.Submissions
            .Where(submission => assignmentIds.Contains(submission.AssignmentId))
            .ToList();
        var userId = GetCurrentUserId();

        ViewBag.InstructorName = instructor.FullName;
        ViewBag.InstructorEmail = instructor.Email;
        ViewBag.InstructorDepartment = instructor.Department;
        ViewBag.CourseCount = ownedCourses.Count;
        ViewBag.StudentCount = ownedStudents.Count;
        ViewBag.AssignmentCount = ownedAssignments.Count;
        ViewBag.SubmissionCount = submissions.Count;
        ViewBag.OwnedCourses = ownedCourses
            .Select(course => new CourseListItemViewModel
            {
                Id = course.Id,
                CourseCode = course.CourseCode,
                Name = course.Name,
                InstructorId = instructor.Id,
                InstructorName = instructor.FullName,
                InstructorEmail = instructor.Email,
                Capacity = course.Capacity,
                Enrolled = enrolledCounts.GetValueOrDefault(course.Id)
            })
            .ToList();
        ViewBag.UpcomingAssignments = ownedAssignments
            .Where(assignment => assignment.DueDate.Date >= DateTime.Today)
            .OrderBy(assignment => assignment.DueDate)
            .Take(5)
            .Select(assignment =>
            {
                var course = ownedCourses.First(course => course.Id == assignment.CourseId);
                return new LecturerAssignmentViewModel
                {
                    Id = assignment.Id,
                    CourseId = assignment.CourseId,
                    CourseCode = course.CourseCode,
                    CourseName = course.Name,
                    Title = assignment.Title,
                    DueDate = assignment.DueDate,
                    MaxScore = assignment.MaxScore,
                    SubmissionCount = submissions.Count(item => item.AssignmentId == assignment.Id)
                };
            })
            .ToList();
        ViewBag.UnreadMessageCount = data.Messages.Count(item =>
            item.RecipientUserId == userId && !item.IsRead);
        return View();
    }

    [HttpGet]
    public IActionResult MyCourses() => RedirectToAction("Index", "Courses");

    [HttpGet]
    public IActionResult ManageCourse() => RedirectToAction("Index", "Courses");

    [HttpGet]
    public IActionResult Assignments()
    {
        if (!TryGetInstructorId(out var instructorId))
        {
            return Forbid();
        }

        var ownedCourseIds = courses.GetAll()
            .Where(course => course.InstructorId == instructorId)
            .ToDictionary(course => course.Id, course => course);
        var model = data.Assignments
            .Where(assignment => ownedCourseIds.ContainsKey(assignment.CourseId))
            .Select(assignment =>
            {
                var course = ownedCourseIds[assignment.CourseId];
                return new LecturerAssignmentViewModel
                {
                    Id = assignment.Id,
                    CourseId = assignment.CourseId,
                    CourseCode = course.CourseCode,
                    CourseName = course.Name,
                    Title = assignment.Title,
                    Description = assignment.Description,
                    DueDate = assignment.DueDate,
                    MaxScore = assignment.MaxScore,
                    SubmissionCount = data.Submissions.Count(item => item.AssignmentId == assignment.Id)
                };
            })
            .OrderByDescending(item => item.DueDate)
            .ToList();
        return View(model);
    }

    [HttpGet]
    public IActionResult CreateAssignment(int? courseId)
    {
        if (!TryGetInstructorId(out var instructorId))
        {
            return Forbid();
        }

        var ownedCourses = courses.GetAll().Where(course => course.InstructorId == instructorId).ToList();
        ViewBag.Courses = ownedCourses;
        return View("AssignmentForm", new AssignmentFormViewModel
        {
            CourseId = courseId is int id && ownedCourses.Any(course => course.Id == id) ? id : 0
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CreateAssignment(AssignmentFormViewModel model)
    {
        if (!TryGetOwnedCourse(model.CourseId, out _))
        {
            return Forbid();
        }
        if (!ModelState.IsValid)
        {
            ViewBag.Courses = GetOwnedCourses();
            return View("AssignmentForm", model);
        }

        lock (data.SyncRoot)
        {
            var updated = data.Assignments.Select(Clone).ToList();
            var id = updated.Count == 0 ? 1 : updated.Max(item => item.Id) + 1;
            updated.Add(new Assignment
            {
                Id = id,
                CourseId = model.CourseId,
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                DueDate = model.DueDate.Date,
                MaxScore = model.MaxScore
            });
            data.SaveAssignments(updated);
            data.Assignments = updated;
        }

        TempData["Success"] = "Đã giao bài tập.";
        return RedirectToAction(nameof(Assignments));
    }

    [HttpGet]
    public IActionResult Submissions(int id)
    {
        var assignment = data.Assignments.FirstOrDefault(item => item.Id == id);
        if (assignment is null)
        {
            return NotFound();
        }
        if (!TryGetOwnedCourse(assignment.CourseId, out var course))
        {
            return Forbid();
        }

        var submissionRows = data.Submissions
            .Where(item => item.AssignmentId == id)
            .Select(item =>
            {
                var student = students.GetById(item.StudentId);
                return new SubmissionGradeViewModel
                {
                    SubmissionId = item.Id,
                    StudentId = item.StudentId,
                    StudentCode = student?.StudentCode ?? "",
                    StudentName = student?.FullName ?? "Không xác định",
                    SubmittedAt = item.SubmittedAt,
                    Content = item.Content,
                    MaxScore = assignment.MaxScore,
                    Score = item.Score,
                    Feedback = item.Feedback
                };
            })
            .ToList();
        ViewBag.AssignmentTitle = assignment.Title;
        ViewBag.CourseName = course.Name;
        ViewBag.AssignmentId = id;
        ViewBag.MaxScore = assignment.MaxScore;
        return View(submissionRows);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Grade(int assignmentId, int submissionId, double score, string? feedback)
    {
        var assignment = data.Assignments.FirstOrDefault(item => item.Id == assignmentId);
        if (assignment is null)
        {
            return NotFound();
        }
        if (!TryGetOwnedCourse(assignment.CourseId, out _))
        {
            return Forbid();
        }
        if (score < 0 || score > assignment.MaxScore)
        {
            TempData["Error"] = $"Điểm phải từ 0 đến {assignment.MaxScore}.";
            return RedirectToAction(nameof(Submissions), new { id = assignmentId });
        }

        lock (data.SyncRoot)
        {
            var submission = data.Submissions.FirstOrDefault(item => item.Id == submissionId);
            if (submission is null)
            {
                return NotFound();
            }
            submission.Score = score;
            submission.Feedback = feedback?.Trim() ?? string.Empty;
            data.SaveSubmissions(data.Submissions);
        }
        TempData["Success"] = "Đã cập nhật điểm.";
        return RedirectToAction(nameof(Submissions), new { id = assignmentId });
    }

    [HttpGet]
    public IActionResult Calendar()
    {
        if (!TryGetInstructorId(out var instructorId))
        {
            return Forbid();
        }
        var courseIds = courses.GetAll()
            .Where(course => course.InstructorId == instructorId)
            .ToDictionary(course => course.Id, course => course.Name);
        var items = data.Assignments
            .Where(assignment => courseIds.ContainsKey(assignment.CourseId))
            .OrderBy(assignment => assignment.DueDate)
            .Select(assignment => new
            {
                assignment.Id,
                assignment.Title,
                assignment.DueDate,
                CourseName = courseIds[assignment.CourseId]
            })
            .ToList();
        ViewBag.CalendarItems = items;
        return View();
    }

    [HttpGet]
    public IActionResult Messages()
    {
        var userId = GetCurrentUserId();
        foreach (var message in data.Messages.Where(item => item.RecipientUserId == userId))
        {
            message.IsRead = true;
        }
        data.SaveMessages(data.Messages);

        var users = accounts.GetUsers();
        ViewBag.Users = users
            .Where(user => user.Id != userId)
            .Select(user => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(
                $"{user.DisplayName} ({user.Role})",
                user.Id.ToString()))
            .ToList();
        ViewBag.Messages = data.Messages
            .Where(item => item.SenderUserId == userId || item.RecipientUserId == userId)
            .OrderByDescending(item => item.SentAt)
            .Select(item => new
            {
                item.Id,
                item.Subject,
                item.Body,
                item.SentAt,
                Direction = item.SenderUserId == userId ? "Đã gửi" : "Đã nhận",
                SenderName = users.FirstOrDefault(user => user.Id == item.SenderUserId)?.DisplayName ?? "Không xác định"
            })
            .ToList();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SendMessage(int recipientUserId, string subject, string body)
    {
        if (recipientUserId <= 0 || string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(body))
        {
            TempData["Error"] = "Vui lòng nhập người nhận, tiêu đề và nội dung.";
            return RedirectToAction(nameof(Messages));
        }
        lock (data.SyncRoot)
        {
            var updated = data.Messages.Select(CloneMessage).ToList();
            updated.Add(new Message
            {
                Id = updated.Count == 0 ? 1 : updated.Max(item => item.Id) + 1,
                SenderUserId = GetCurrentUserId(),
                RecipientUserId = recipientUserId,
                Subject = subject.Trim(),
                Body = body.Trim(),
                SentAt = DateTime.Now,
                IsRead = false
            });
            data.SaveMessages(updated);
            data.Messages = updated;
        }
        TempData["Success"] = "Đã gửi tin nhắn.";
        return RedirectToAction(nameof(Messages));
    }

    [HttpGet]
    public IActionResult Reports()
    {
        if (!TryGetInstructorId(out var instructorId))
        {
            return Forbid();
        }
        var ownedCourses = courses.GetAll()
            .Where(course => course.InstructorId == instructorId)
            .ToList();
        var courseIds = ownedCourses.Select(course => course.Id).ToHashSet();
        var ownedAssignments = data.Assignments
            .Where(assignment => courseIds.Contains(assignment.CourseId))
            .ToList();
        var rows = ownedCourses.Select(course =>
        {
            var courseAssignments = ownedAssignments
                .Where(assignment => assignment.CourseId == course.Id)
                .ToList();
            var assignmentIds = courseAssignments.Select(assignment => assignment.Id).ToHashSet();
            var gradedCount = data.Submissions.Count(submission =>
                assignmentIds.Contains(submission.AssignmentId) && submission.Score.HasValue);
            var studentCount = data.Enrollments
                .Count(enrollment => enrollment.CourseId == course.Id);
            return new
            {
                course.CourseCode,
                course.Name,
                StudentCount = studentCount,
                AssignmentCount = courseAssignments.Count,
                GradedCount = gradedCount
            };
        }).ToList();
        ViewBag.ReportRows = rows;
        return View();
    }

    [HttpGet]
    public IActionResult Settings() => View();

    private int GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out var userId) ? userId : 0;
    }

    private bool TryGetInstructorProfile(out Instructor instructor)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var userId))
        {
            instructor = new Instructor();
            return false;
        }

        var resolved = accounts.EnsureInstructorProfile(userId);
        if (resolved is null)
        {
            instructor = new Instructor();
            return false;
        }

        instructor = resolved;
        return true;
    }

    private bool TryGetInstructorId(out int instructorId)
    {
        if (TryGetInstructorProfile(out var instructor))
        {
            instructorId = instructor.Id;
            return instructorId > 0;
        }

        instructorId = 0;
        return false;
    }

    private bool TryGetOwnedCourse(int courseId, out Course course)
    {
        course = courses.GetById(courseId) ?? new Course();
        return TryGetInstructorId(out var instructorId)
            && course.InstructorId == instructorId;
    }

    private IReadOnlyList<Course> GetOwnedCourses()
    {
        if (!TryGetInstructorId(out var instructorId))
        {
            return [];
        }
        return courses.GetAll().Where(course => course.InstructorId == instructorId).ToList();
    }

    private static Assignment Clone(Assignment assignment) => new()
    {
        Id = assignment.Id,
        CourseId = assignment.CourseId,
        Title = assignment.Title,
        Description = assignment.Description,
        DueDate = assignment.DueDate,
        MaxScore = assignment.MaxScore
    };

    private static Message CloneMessage(Message message) => new()
    {
        Id = message.Id,
        SenderUserId = message.SenderUserId,
        RecipientUserId = message.RecipientUserId,
        Subject = message.Subject,
        Body = message.Body,
        SentAt = message.SentAt,
        IsRead = message.IsRead
    };
}
