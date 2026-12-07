using System.ComponentModel.DataAnnotations;

namespace StudentManagerment.ViewModels;

public sealed class InstructorFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100)]
    [Display(Name = "Họ và tên")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập khoa/bộ môn.")]
    [StringLength(100)]
    [Display(Name = "Khoa / bộ môn")]
    public string Department { get; set; } = string.Empty;
}

