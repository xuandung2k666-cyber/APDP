using System.ComponentModel.DataAnnotations;

namespace StudentManagerment.Models.Api;

public sealed class CreateUserRequest
{
    [Required, StringLength(100)]
    public string DisplayName { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 8)]
    public string Password { get; init; } = string.Empty;

    [Required]
    public string Role { get; init; } = string.Empty;

    public int? StudentId { get; init; }
    public int? InstructorId { get; init; }
}
