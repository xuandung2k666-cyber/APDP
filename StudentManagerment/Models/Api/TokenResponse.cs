namespace StudentManagerment.Models.Api;

public sealed record TokenResponse(
    string AccessToken,
    string TokenType,
    DateTime ExpiresAtUtc,
    int UserId,
    string Email,
    string DisplayName,
    string Role);
