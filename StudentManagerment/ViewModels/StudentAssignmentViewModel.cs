namespace StudentManagerment.ViewModels;

public sealed class StudentAssignmentViewModel
{
    public int AssignmentId { get; set; }
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public double MaxScore { get; set; }
    public string? SubmissionContent { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public double? Score { get; set; }
    public string Feedback { get; set; } = string.Empty;
}
