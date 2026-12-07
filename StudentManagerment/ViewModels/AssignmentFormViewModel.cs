using System.ComponentModel.DataAnnotations;

namespace StudentManagerment.ViewModels;

public sealed class AssignmentFormViewModel
{
    public int Id { get; set; }
    [Required]
    public int CourseId { get; set; }
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;
    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;
    [Required]
    public DateTime DueDate { get; set; } = DateTime.Today.AddDays(7);
    [Range(1, 100)]
    public double MaxScore { get; set; } = 10;
}
