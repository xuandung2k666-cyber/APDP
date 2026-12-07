using System.ComponentModel.DataAnnotations;

namespace StudentManagerment.Models.Api;

public sealed class RegisterRequest
{
    [Required, StringLength(100)]
    public string DisplayName { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 8)]
    public string Password { get; init; } = string.Empty;

    [Required]
    public DateTime DateOfBirth { get; init; } = DateTime.Today.AddYears(-18);
}
