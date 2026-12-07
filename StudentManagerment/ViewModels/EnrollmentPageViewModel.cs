using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace StudentManagerment.ViewModels;

public sealed class EnrollmentPageViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn sinh viên.")]
    [Display(Name = "Sinh viên")]
    public int StudentId { get; set; }

    [Display(Name = "Khóa học")]
    public int? CourseId { get; set; }

    public List<SelectListItem> Students { get; set; } = [];
    public List<SelectListItem> Courses { get; set; } = [];
    public List<EnrollmentRowViewModel> Enrollments { get; set; } = [];
}

public sealed class EnrollmentRowViewModel
{
    public int StudentId { get; init; }
    public string StudentCode { get; init; } = string.Empty;
    public string StudentName { get; init; } = string.Empty;
    public string CourseName { get; init; } = "Chưa đăng ký";
}
