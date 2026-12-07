using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using StudentManagerment.Models;
using StudentManagerment.Services;
using StudentManagerment.ViewModels;
using StudentManagerment.Data;

namespace StudentManagerment.Controllers;

[Authorize(Roles = AccountRole.Admin)]
public sealed class EnrollmentsController(
    IStudentService students,
    ICourseService courses,
    CsvSchoolData data) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View(PopulateChoices(new EnrollmentPageViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Save(EnrollmentPageViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Index", PopulateChoices(model));
        }

        var student = students.GetById(model.StudentId);
        if (student is null)
        {
            ModelState.AddModelError(nameof(model.StudentId), "Sinh viên không tồn tại.");
            return View("Index", PopulateChoices(model));
        }

        try
        {
            student.CourseId = model.CourseId;
            students.Update(student);
            lock (data.SyncRoot)
            {
                data.Enrollments.RemoveAll(item => item.StudentId == student.Id);
                if (model.CourseId.HasValue)
                {
                    data.Enrollments.Add(new Enrollment
                    {
                        StudentId = student.Id,
                        CourseId = model.CourseId.Value
                    });
                }
                data.SaveEnrollments(data.Enrollments);
            }
            TempData["Success"] = model.CourseId.HasValue
                ? "Đã ghi danh sinh viên vào khóa học."
                : "Đã hủy ghi danh sinh viên.";
            return RedirectToAction(nameof(Index));
        }
        catch (SchoolRuleException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Index", PopulateChoices(model));
        }
    }

    private EnrollmentPageViewModel PopulateChoices(EnrollmentPageViewModel model)
    {
        var allStudents = students.GetAll();
        var courseNames = courses.GetAll().ToDictionary(course => course.Id, course => course.Name);
        model.Students = allStudents
            .OrderBy(student => student.StudentCode)
            .Select(student => new SelectListItem(
                $"{student.StudentCode} - {student.FullName}",
                student.Id.ToString()))
            .ToList();
        model.Courses = courses.GetAll()
            .OrderBy(course => course.Name)
            .Select(course => new SelectListItem(
                course.Name,
                course.Id.ToString()))
            .ToList();
        model.Enrollments = allStudents
            .OrderBy(student => student.StudentCode)
            .Select(student => new EnrollmentRowViewModel
            {
                StudentId = student.Id,
                StudentCode = student.StudentCode,
                StudentName = student.FullName,
                CourseName = student.CourseId is int courseId
                    ? courseNames.GetValueOrDefault(courseId, "Không xác định")
                    : "Chưa đăng ký"
            })
            .ToList();
        return model;
    }
}
