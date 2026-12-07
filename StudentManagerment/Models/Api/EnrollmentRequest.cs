using System.ComponentModel.DataAnnotations;

namespace StudentManagerment.Models.Api;

public sealed class EnrollmentRequest
{
    [Range(1, int.MaxValue)]
    public int StudentId { get; init; }

    public int? CourseId { get; init; }
}
