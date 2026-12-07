namespace StudentManagerment.ViewModels;

public sealed class StudentListItemViewModel
{
    public int Id { get; init; }
    public string StudentCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public DateTime DateOfBirth { get; init; }
    public string CourseName { get; init; } = "Chưa đăng ký";
}
