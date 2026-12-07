using System.ComponentModel.DataAnnotations;

namespace StudentManagerment.Models.Api;

public sealed class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 6)]
    public string Password { get; init; } = string.Empty;
}
