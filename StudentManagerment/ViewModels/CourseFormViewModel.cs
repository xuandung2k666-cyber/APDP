using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace StudentManagerment.ViewModels;

public sealed class CourseFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã khóa học.")]
    [StringLength(20)]
    [Display(Name = "Mã khóa học")]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên khóa học.")]
    [StringLength(100)]
    [Display(Name = "Tên khóa học")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Giảng viên phụ trách")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn giảng viên.")]
    public int InstructorId { get; set; }

    [Display(Name = "Sĩ số tối đa")]
    [Range(1, 500, ErrorMessage = "Sĩ số tối đa phải từ 1 đến 500.")]
    public int Capacity { get; set; } = 30;

    public List<SelectListItem> Instructors { get; set; } = [];
}
