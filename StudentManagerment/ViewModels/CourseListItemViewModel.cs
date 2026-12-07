namespace StudentManagerment.ViewModels;

public sealed class CourseListItemViewModel
{
    public int Id { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int InstructorId { get; init; }
    public string InstructorName { get; init; } = string.Empty;
    public string InstructorEmail { get; init; } = string.Empty;
    public int Capacity { get; init; }
    public int Enrolled { get; init; }
    public bool IsJoined { get; init; }
}
