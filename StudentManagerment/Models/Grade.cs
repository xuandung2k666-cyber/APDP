namespace StudentManagerment.Models;

public sealed class Grade
{
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public double MidtermScore { get; set; }
    public double FinalScore { get; set; }
}
