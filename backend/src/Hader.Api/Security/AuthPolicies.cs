using System.Security.Claims;
using Hader.Application.Interfaces;
using Hader.Domain.Common;
using Hader.Domain.Enums;

namespace Hader.Api.Security;

public static class AuthPolicies
{
    public const string AuthenticatedAccess = "AuthenticatedAccess";
    public const string MobileAuthenticatedAccess = "MobileAuthenticatedAccess";
    public const string EmployeeOnly = "EmployeeOnly";
    public const string AdminOnly = "AdminOnly";
    public const string PlatformSuperAdminOnly = "PlatformSuperAdminOnly";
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

    public static Guid GetWebSessionId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("web_session_id");
        return Guid.TryParse(raw, out var id)
            ? id
            : throw new UnauthorizedAccessException("Missing web session identifier claim.");
    }

    public static Guid? TryGetWebSessionId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("web_session_id");
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    public static Guid? TryGetCompanyId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("company_id");
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    public static UserRole? TryGetRole(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.Role) ?? user.FindFirstValue("role");
        return Enum.TryParse<UserRole>(raw, ignoreCase: true, out var role) ? role : null;
    }

    public static string? GetSessionType(this ClaimsPrincipal user) =>
        user.FindFirstValue("session_type");

    public static string? GetTokenUse(this ClaimsPrincipal user) =>
        user.FindFirstValue("token_use");

    public static bool IsOnboardingChangePassword(this ClaimsPrincipal user) =>
        string.Equals(user.GetTokenUse(), TokenScopes.OnboardingChangePassword, StringComparison.Ordinal);
}

public sealed class HttpContextTenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpContextTenantContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public Guid? UserId => Principal?.Identity?.IsAuthenticated == true ? Principal.TryGetUserId() : null;
    public Guid? CompanyId => Principal?.Identity?.IsAuthenticated == true ? Principal.TryGetCompanyId() : null;
    public UserRole? Role => Principal?.Identity?.IsAuthenticated == true ? Principal.TryGetRole() : null;
    public string? SessionType => Principal?.Identity?.IsAuthenticated == true ? Principal.GetSessionType() : null;
    public Guid? DeviceId => Principal?.Identity?.IsAuthenticated == true ? Principal.TryGetDeviceId() : null;
    public Guid? WebSessionId => Principal?.Identity?.IsAuthenticated == true ? Principal.TryGetWebSessionId() : null;
    public bool IsPlatformSuperAdmin => Role == UserRole.PlatformSuperAdmin && !CompanyId.HasValue;

    public Guid RequireCompanyId()
    {
        return CompanyId
            ?? throw AppException.Forbidden(ErrorCodes.Forbidden, "Tenant company context is required.");
    }
}
