using Hader.Domain.Enums;

namespace Hader.Application.Interfaces;

/// <summary>
/// Resolves authenticated tenant and caller identity exclusively from verified server-side claims.
/// </summary>
public interface ITenantContext
{
    Guid? UserId { get; }
    Guid? CompanyId { get; }
    UserRole? Role { get; }
    string? SessionType { get; }
    Guid? DeviceId { get; }
    Guid? WebSessionId { get; }
    bool IsPlatformSuperAdmin { get; }

    Guid RequireCompanyId();
}
