namespace StudentManagerment.Services;

public sealed record JwtTokenOptions(string SigningKey, string Issuer, string Audience, int LifetimeMinutes);
