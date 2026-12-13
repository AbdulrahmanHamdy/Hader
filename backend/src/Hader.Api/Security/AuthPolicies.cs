using System.Security.Claims;
using Hader.Application.Interfaces;

namespace Hader.Api.Security;

public static class AuthPolicies
{
    public const string AuthenticatedAccess = "AuthenticatedAccess";
    public const string EmployeeOnly = "EmployeeOnly";
    public const string AdminOnly = "AdminOnly";
    public const string OnboardingChangePassword = "OnboardingChangePassword";
    public const string OnboardingRegisterDevice = "OnboardingRegisterDevice";
    public const string ChangePasswordAny = "ChangePasswordAny";
}

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id)
            ? id
            : throw new UnauthorizedAccessException("Missing user identifier claim.");
    }

    public static Guid? TryGetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    public static Guid GetDeviceId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("device_id");
        return Guid.TryParse(raw, out var id)
            ? id
            : throw new UnauthorizedAccessException("Missing device identifier claim.");
    }

    public static Guid? TryGetDeviceId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("device_id");
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    public static string? GetTokenUse(this ClaimsPrincipal user) =>
        user.FindFirstValue("token_use");

    public static bool IsOnboardingChangePassword(this ClaimsPrincipal user) =>
        string.Equals(user.GetTokenUse(), TokenScopes.OnboardingChangePassword, StringComparison.Ordinal);
}
