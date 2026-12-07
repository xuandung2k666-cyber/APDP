namespace StudentManagerment.ViewModels;

public sealed class InstructorListItemViewModel
{
    public int Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;
    public int CourseCount { get; init; }
    public IReadOnlyList<string> CourseNames { get; init; } = [];
}
