namespace StudentManagerment.ViewModels;

public sealed class StudentDashboardViewModel
{
    public int JoinedCourseCount { get; set; }
    public int AssignmentCount { get; set; }
    public int SubmittedAssignmentCount { get; set; }
    public int GradedAssignmentCount { get; set; }
    public int UnreadMessageCount { get; set; }
    public IReadOnlyList<StudentAssignmentViewModel> UpcomingAssignments { get; set; } = [];
}
