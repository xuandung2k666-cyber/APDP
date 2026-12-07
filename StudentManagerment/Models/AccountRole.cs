namespace StudentManagerment.Models;

public static class AccountRole
{
    public const string Admin = "Admin";
    public const string Lecturer = "Lecturer";
    public const string Instructor = "Instructor";
    public const string Teacher = "Teacher";
    public const string Student = "Student";

    public static bool IsValid(string? role) =>
        role is Admin or Lecturer or Instructor or Teacher or Student;

    public static string Normalize(string role) =>
        role.Trim().ToLowerInvariant() switch
        {
            "admin" => Admin,
            "student" => Student,
            "lecturer" or "teacher" or "instructor" => Lecturer,
            _ => role.Trim()
        };
}
