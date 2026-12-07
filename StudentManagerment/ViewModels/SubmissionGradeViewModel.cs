namespace StudentManagerment.ViewModels;

public sealed class SubmissionGradeViewModel
{
    public int SubmissionId { get; set; }
    public int StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public string Content { get; set; } = string.Empty;
    public double MaxScore { get; set; }
    public double? Score { get; set; }
    public string Feedback { get; set; } = string.Empty;
}
