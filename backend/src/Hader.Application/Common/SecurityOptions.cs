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
    public string CompanyName { get; set; } = "Hader";
    public string CompanyEmail { get; set; } = "contact@hader.local";
    public string FullName { get; set; } = "System Administrator";
    public string Email { get; set; } = "admin@hader.local";
    public string TemporaryPassword { get; set; } = string.Empty;
}

public sealed class SeedPlatformAdminOptions
{
    public const string SectionName = "SeedPlatformAdmin";
    public string FullName { get; set; } = "Platform Super Admin";
    public string Email { get; set; } = "superadmin@hader.local";
    public string TemporaryPassword { get; set; } = string.Empty;
}

public sealed class FirebaseOptions
{
    public const string SectionName = "Firebase";
    public string ProjectId { get; set; } = string.Empty;
    public string ClientEmail { get; set; } = string.Empty;
    public string PrivateKey { get; set; } = string.Empty;
    public string ServiceAccountPath { get; set; } = string.Empty;
}

public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool UseSsl { get; set; } = true;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = "Hader SaaS";
    public string WebPortalUrl { get; set; } = string.Empty;
}
