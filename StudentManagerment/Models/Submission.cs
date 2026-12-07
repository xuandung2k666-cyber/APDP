namespace StudentManagerment.Models;

public sealed class Submission
{
    public int Id { get; set; }
    public int AssignmentId { get; set; }
    public int StudentId { get; set; }
    public DateTime SubmittedAt { get; set; }
    public string Content { get; set; } = string.Empty;
    public double? Score { get; set; }
    public string Feedback { get; set; } = string.Empty;
}
