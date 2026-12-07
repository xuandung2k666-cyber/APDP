using StudentManagerment.Models;

namespace StudentManagerment.Services;

public sealed record TokenResult(User User, string AccessToken, DateTime ExpiresAtUtc);
