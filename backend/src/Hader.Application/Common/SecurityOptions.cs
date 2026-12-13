namespace Hader.Application.Common;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "Hader.Api";
    public string Audience { get; set; } = "Hader.Mobile";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 14;
    public int OnboardingTokenMinutes { get; set; } = 5;
}

public sealed class SeedAdminOptions
{
    public const string SectionName = "SeedAdmin";
    public string FullName { get; set; } = "System Administrator";
    public string Email { get; set; } = "admin@hader.local";
    public string TemporaryPassword { get; set; } = string.Empty;
}
