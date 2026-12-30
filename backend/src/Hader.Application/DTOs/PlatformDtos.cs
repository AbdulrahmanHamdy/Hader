using Hader.Domain.Enums;

namespace Hader.Application.DTOs;

public sealed record PlatformDashboardDto(
    int TotalCompanies,
    int ActiveCompanies,
    int SuspendedCompanies,
    int DeactivatedCompanies,
    int PendingRegistrationRequests,
    int TotalEmployees,
    int ActiveEmployees,
    int PresentEmployeesToday,
    int AbsentEmployeesToday,
    int LateEmployeesToday,
    IReadOnlyList<PlatformActivityItemDto> RecentActivity,
    IReadOnlyList<CompanyOverviewItemDto> CompanyOverview);

public sealed record CompanyOverviewItemDto(
    Guid CompanyId,
    string Name,
    string Slug,
    CompanyStatus Status,
    int TotalEmployees,
    int ActiveEmployees,
    int PresentToday,
    int LateToday,
    int AbsentToday,
    DateTime? LastActivityAtUtc);

public sealed record PlatformCompanyListItemDto(
    Guid Id,
    string Name,
    string Slug,
    string? LegalName,
    string Email,
    string? Phone,
    string? Industry,
    CompanyStatus Status,
    int AdminCount,
    int TotalEmployees,
    int ActiveEmployees,
    int PresentToday,
    int LateToday,
    DateTime? ActivatedAtUtc,
    DateTime CreatedAtUtc);

public sealed record PlatformAdminSummaryDto(
    Guid Id,
    Guid CompanyId,
    string CompanyName,
    CompanyStatus CompanyStatus,
    string FullName,
    string Email,
    string? Phone,
    AdminTier? AdminTier,
    bool IsActive,
    bool MustChangePassword,
    bool HasActiveDevice,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record PlatformCompanyDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string? LegalName,
    string Email,
    string? Phone,
    string? Address,
    string? Industry,
    CompanyStatus Status,
    string? SubscriptionPlanCode,
    string? SuspensionReason,
    DateTime? ActivatedAtUtc,
    DateTime? SuspendedAtUtc,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    IReadOnlyList<PlatformAdminSummaryDto> Administrators,
    int TotalEmployees,
    int ActiveEmployees,
    int PresentToday,
    int LateToday,
    int AbsentToday,
    int CheckedOutToday,
    IReadOnlyList<DailyAttendanceTrendPointDto> AttendanceTrend,
    IReadOnlyList<PlatformActivityItemDto> RecentActivity);

public sealed record UpdateCompanyProfileRequest(
    string Name,
    string? LegalName,
    string Email,
    string? Phone,
    string? Address,
    string? Industry);

public sealed record CompanyStatusChangeRequest(
    string? Reason = null,
    bool ConfirmLegacyRecovery = false);

public sealed record UpdateCompanyAdminRequest(
    string FullName,
    string Email,
    string? Phone);

public sealed record PlatformResetAdminPasswordRequest(
    string? TemporaryPassword = null);

public sealed record PlatformResetAdminPasswordResultDto(
    Guid UserId,
    string Email,
    string TemporaryPassword,
    bool EmailDelivered);

public sealed record PlatformActivityItemDto(
    Guid Id,
    Guid? CompanyId,
    string? CompanyName,
    Guid? ActorId,
    string? ActorName,
    string Action,
    string Entity,
    string? EntityId,
    string? OldValue,
    string? NewValue,
    string? IpAddress,
    DateTime CreatedAtUtc);

public sealed record DailyAttendanceTrendPointDto(
    DateOnly Date,
    int PresentCount,
    int LateCount,
    int AbsentCount);

public sealed record RegistrationFunnelDto(
    int Pending,
    int Approved,
    int Rejected);

public sealed record CompanyAttendanceRankDto(
    Guid CompanyId,
    string CompanyName,
    int ActiveEmployees,
    int PresentDaysInRange,
    int LateDaysInRange);

public sealed record PlatformAnalyticsDto(
    int Days,
    DateOnly FromDate,
    DateOnly ToDate,
    int TotalCompanies,
    int ActiveCompanies,
    int SuspendedCompanies,
    int DeactivatedCompanies,
    RegistrationFunnelDto RegistrationFunnel,
    IReadOnlyList<DailyAttendanceTrendPointDto> DailyAttendanceTrend,
    IReadOnlyList<CompanyAttendanceRankDto> TopCompanies);

public sealed record PlatformSettingsOverviewDto(
    bool DatabaseHealthy,
    string EnvironmentName,
    bool SmtpConfigured,
    bool PushConfigured,
    string? WebPortalUrl,
    int TotalCompanies,
    int TotalPlatformAdmins);
