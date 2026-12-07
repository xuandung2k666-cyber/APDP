namespace StudentManagerment.ViewModels;

public sealed class GradePageViewModel
{
    public List<GradeRowViewModel> Rows { get; set; } = [];
}

public sealed class GradeRowViewModel
{
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public double MidtermScore { get; set; }
    public double FinalScore { get; set; }
    public double AverageScore => MidtermScore * 0.4 + FinalScore * 0.6;
}
