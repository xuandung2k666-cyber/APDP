namespace StudentManagerment.Models.Api;

public sealed record CurrentUserResponse(
    int UserId,
    string Email,
    string DisplayName,
    string Role);
