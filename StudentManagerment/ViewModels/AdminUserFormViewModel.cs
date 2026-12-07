using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace StudentManagerment.ViewModels;

public sealed class AdminUserFormViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100)]
    [Display(Name = "Họ và tên")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Mật khẩu phải có từ 8 đến 128 ký tự.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Vai trò")]
    public string Role { get; set; } = "Student";

    [Display(Name = "Hồ sơ sinh viên")]
    public int? StudentId { get; set; }

    [Display(Name = "Hồ sơ giảng viên")]
    public int? InstructorId { get; set; }

    public List<SelectListItem> Students { get; set; } = [];
    public List<SelectListItem> Instructors { get; set; } = [];
}
