using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentManagerment.Models;
using StudentManagerment.Services;
using StudentManagerment.ViewModels;

namespace StudentManagerment.Controllers;

[Authorize]
public sealed class InstructorsController(
    IInstructorService instructors,
    ICourseService courses,
    IAccountService accounts) : Controller
{
    [Authorize(Roles = "Admin,Lecturer,Instructor,Teacher")]
    public IActionResult Index()
    {
        accounts.EnsureAllLecturerProfiles();
        var coursesByInstructor = courses.GetAll()
            .GroupBy(course => course.InstructorId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderBy(c => c.CourseCode)
                    .Select(c => $"{c.CourseCode} - {c.Name}")
                    .ToList());
        var model = instructors.GetAll().OrderBy(item => item.FullName).Select(instructor =>
        {
            var assignedCourses = coursesByInstructor.GetValueOrDefault(instructor.Id, []);
            return new InstructorListItemViewModel
            {
                Id = instructor.Id,
                FullName = instructor.FullName,
                Email = instructor.Email,
                Department = instructor.Department,
                CourseCount = assignedCourses.Count,
                CourseNames = assignedCourses
            };
        });
        return View(model);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View("Form", new InstructorFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public IActionResult Create(InstructorFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        try
        {
            instructors.Create(ToInstructor(model));
            TempData["Success"] = "Đã thêm giảng viên.";
            return RedirectToAction(nameof(Index));
        }
        catch (SchoolRuleException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Form", model);
        }
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Edit(int id)
    {
        var instructor = instructors.GetById(id);
        if (instructor is null)
        {
            return NotFound();
        }

        return View("Form", new InstructorFormViewModel
        {
            Id = instructor.Id,
            FullName = instructor.FullName,
            Email = instructor.Email,
            Department = instructor.Department
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public IActionResult Edit(int id, InstructorFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        try
        {
            instructors.Update(ToInstructor(model));
            TempData["Success"] = "Đã cập nhật giảng viên.";
            return RedirectToAction(nameof(Index));
        }
        catch (SchoolRuleException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Form", model);
        }
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        var instructor = instructors.GetById(id);
        return instructor is null ? NotFound() : View(instructor);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public IActionResult DeleteConfirmed(int id)
    {
        try
        {
            instructors.Delete(id);
            TempData["Success"] = "Đã xóa giảng viên.";
        }
        catch (SchoolRuleException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private static Instructor ToInstructor(InstructorFormViewModel model) => new()
    {
        Id = model.Id,
        FullName = model.FullName.Trim(),
        Email = model.Email.Trim(),
        Department = model.Department.Trim()
    };
}
