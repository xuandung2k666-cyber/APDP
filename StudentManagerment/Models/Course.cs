namespace StudentManagerment.Models;

public sealed class Course
{
    public int Id { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int InstructorId { get; set; }
    public int Capacity { get; set; }
}
