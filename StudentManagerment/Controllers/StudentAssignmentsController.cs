using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentManagerment.Data;
using StudentManagerment.Models;
using StudentManagerment.Services;
using StudentManagerment.ViewModels;

namespace StudentManagerment.Controllers;

[Authorize(Roles = AccountRole.Student)]
public sealed class StudentAssignmentsController(
    IAccountService accounts,
    ICourseService courses,
    CsvSchoolData data) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var student = GetCurrentStudent();
        if (student is null)
        {
            TempData["Error"] = "Tài khoản chưa được liên kết với hồ sơ sinh viên.";
            return View(new List<StudentAssignmentViewModel>());
        }

        var courseIds = data.Enrollments
            .Where(item => item.StudentId == student.Id)
            .Select(item => item.CourseId)
            .ToHashSet();
        var courseNames = courses.GetAll()
            .Where(course => courseIds.Contains(course.Id))
            .ToDictionary(course => course.Id, course => course);
        var model = data.Assignments
            .Where(assignment => courseIds.Contains(assignment.CourseId))
            .Select(assignment =>
            {
                var submission = data.Submissions.FirstOrDefault(item =>
                    item.AssignmentId == assignment.Id && item.StudentId == student.Id);
                var course = courseNames[assignment.CourseId];
                return new StudentAssignmentViewModel
                {
                    AssignmentId = assignment.Id,
                    CourseId = assignment.CourseId,
                    CourseCode = course.CourseCode,
                    CourseName = course.Name,
                    Title = assignment.Title,
                    Description = assignment.Description,
                    DueDate = assignment.DueDate,
                    MaxScore = assignment.MaxScore,
                    SubmissionContent = submission?.Content,
                    SubmittedAt = submission?.SubmittedAt,
                    Score = submission?.Score,
                    Feedback = submission?.Feedback ?? string.Empty
                };
            })
            .OrderBy(item => item.DueDate)
            .ToList();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Submit(int assignmentId, string content)
    {
        var student = GetCurrentStudent();
        if (student is null)
        {
            TempData["Error"] = "Tài khoản chưa được liên kết với hồ sơ sinh viên.";
            return RedirectToAction(nameof(Index));
        }
        if (string.IsNullOrWhiteSpace(content))
        {
            TempData["Error"] = "Nội dung bài nộp không được để trống.";
            return RedirectToAction(nameof(Index));
        }

        var assignment = data.Assignments.FirstOrDefault(item => item.Id == assignmentId);
        if (assignment is null)
        {
            return NotFound();
        }
        var isEnrolled = data.Enrollments.Any(item =>
            item.StudentId == student.Id && item.CourseId == assignment.CourseId);
        if (!isEnrolled)
        {
            return Forbid();
        }
        if (assignment.DueDate.Date < DateTime.Today)
        {
            TempData["Error"] = "Đã quá hạn nộp bài.";
            return RedirectToAction(nameof(Index));
        }

        lock (data.SyncRoot)
        {
            var existing = data.Submissions.FirstOrDefault(item =>
                item.AssignmentId == assignmentId && item.StudentId == student.Id);
            if (existing is null)
            {
                var updated = data.Submissions.Select(Clone).ToList();
                updated.Add(new Submission
                {
                    Id = updated.Count == 0 ? 1 : updated.Max(item => item.Id) + 1,
                    AssignmentId = assignmentId,
                    StudentId = student.Id,
                    SubmittedAt = DateTime.Now,
                    Content = content.Trim(),
                    Feedback = string.Empty
                });
                data.SaveSubmissions(updated);
                data.Submissions = updated;
            }
            else
            {
                existing.Content = content.Trim();
                existing.SubmittedAt = DateTime.Now;
                existing.Score = null;
                existing.Feedback = string.Empty;
                data.SaveSubmissions(data.Submissions);
            }
        }

        TempData["Success"] = "Đã nộp bài tập.";
        return RedirectToAction(nameof(Index));
    }

    private Student? GetCurrentStudent()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var account = int.TryParse(claim, out var userId)
            ? accounts.GetUsers().FirstOrDefault(user => user.Id == userId)
            : null;
        return account is null
            ? null
            : accounts.EnsureStudentProfile(account.Id);
    }

    private static Submission Clone(Submission submission) => new()
    {
        Id = submission.Id,
        AssignmentId = submission.AssignmentId,
        StudentId = submission.StudentId,
        SubmittedAt = submission.SubmittedAt,
        Content = submission.Content,
        Score = submission.Score,
        Feedback = submission.Feedback
    };
}
