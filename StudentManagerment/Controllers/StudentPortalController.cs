using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using StudentManagerment.Data;
using StudentManagerment.Models;
using StudentManagerment.Services;
using StudentManagerment.ViewModels;

namespace StudentManagerment.Controllers;

[Authorize(Roles = AccountRole.Student)]
public sealed class StudentPortalController(
    IAccountService accounts,
    ICourseService courses,
    CsvSchoolData data) : Controller
{
    [HttpGet]
    public IActionResult Dashboard()
    {
        var student = GetCurrentStudent();
        if (student is null)
        {
            return View(new StudentDashboardViewModel());
        }

        var courseIds = data.Enrollments
            .Where(item => item.StudentId == student.Id)
            .Select(item => item.CourseId)
            .ToHashSet();
        var assignments = data.Assignments
            .Where(item => courseIds.Contains(item.CourseId))
            .Select(item =>
            {
                var submission = data.Submissions.FirstOrDefault(sub =>
                    sub.AssignmentId == item.Id && sub.StudentId == student.Id);
                var course = courses.GetById(item.CourseId);
                return new StudentAssignmentViewModel
                {
                    AssignmentId = item.Id,
                    CourseId = item.CourseId,
                    CourseCode = course?.CourseCode ?? "",
                    CourseName = course?.Name ?? "",
                    Title = item.Title,
                    Description = item.Description,
                    DueDate = item.DueDate,
                    MaxScore = item.MaxScore,
                    SubmittedAt = submission?.SubmittedAt,
                    Score = submission?.Score,
                    Feedback = submission?.Feedback ?? ""
                };
            })
            .ToList();
        var userId = GetCurrentUserId();
        var model = new StudentDashboardViewModel
        {
            JoinedCourseCount = courseIds.Count,
            AssignmentCount = assignments.Count,
            SubmittedAssignmentCount = assignments.Count(item => item.SubmittedAt.HasValue),
            GradedAssignmentCount = assignments.Count(item => item.Score.HasValue),
            UnreadMessageCount = data.Messages.Count(item =>
                item.RecipientUserId == userId && !item.IsRead),
            UpcomingAssignments = assignments
                .Where(item => item.DueDate.Date >= DateTime.Today)
                .OrderBy(item => item.DueDate)
                .Take(5)
                .ToList()
        };
        return View(model);
    }

    [HttpGet]
    public IActionResult Calendar()
    {
        var student = GetCurrentStudent();
        var courseIds = student is null
            ? new HashSet<int>()
            : data.Enrollments
                .Where(item => item.StudentId == student.Id)
                .Select(item => item.CourseId)
                .ToHashSet();
        var courseNames = courses.GetAll()
            .Where(course => courseIds.Contains(course.Id))
            .ToDictionary(course => course.Id, course => course.Name);
        var items = data.Assignments
            .Where(item => courseIds.Contains(item.CourseId))
            .OrderBy(item => item.DueDate)
            .Select(item => new
            {
                item.Id,
                item.Title,
                item.DueDate,
                CourseName = courseNames.GetValueOrDefault(item.CourseId, "")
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
            .Select(user => new SelectListItem(
                $"{user.DisplayName} ({user.Role})",
                user.Id.ToString()))
            .ToList();
        var model = data.Messages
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
        ViewBag.Messages = model;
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
            var updated = data.Messages.Select(Clone).ToList();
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
    public IActionResult Settings() => View();

    private Student? GetCurrentStudent()
    {
        var userId = GetCurrentUserId();
        return accounts.EnsureStudentProfile(userId);
    }

    private int GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out var userId) ? userId : 0;
    }

    private static Message Clone(Message message) => new()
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
