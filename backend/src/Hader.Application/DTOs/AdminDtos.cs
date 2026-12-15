using Hader.Domain.Enums;

namespace Hader.Application.DTOs;

public sealed record DashboardDto(
    DateOnly WorkDate,
    int TotalActiveEmployees,
    int PresentCount,
    int LateCount,
    int AbsentCount,
    int CheckedOutCount,
    int MissingCheckOutPreviousDaysCount);

public sealed record EmployeeDeviceDto(
    Guid Id,
    DevicePlatform Platform,
    string Model,
    DateTime RegisteredAtUtc);

public sealed record EmployeeListDto(
    Guid Id,
    string FullName,
    string Email,
    string? Phone,
    UserRole Role,
    string? JobTitle,
    bool IsActive,
    bool MustChangePassword,
    bool HasActiveDevice,
    DateTime CreatedAtUtc);

public sealed record EmployeeDetailDto(
    Guid Id,
    string FullName,
    string Email,
    string? Phone,
    UserRole Role,
    string? JobTitle,
    bool IsActive,
    bool MustChangePassword,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    EmployeeDeviceDto? ActiveDevice);

public sealed record CreateEmployeeRequest(
    string FullName,
    string Email,
    string? Phone,
    UserRole Role,
    string? JobTitle,
    string TemporaryPassword);

public sealed record UpdateEmployeeRequest(
    string FullName,
    string Email,
    string? Phone,
    UserRole Role,
    string? JobTitle);

public sealed record UpdateEmployeeStatusRequest(bool IsActive);

public sealed record ResetPasswordRequest(string TemporaryPassword);

public sealed record RecoveryCodesResponse(IReadOnlyList<string> Codes);

public sealed record CompanySettingsDto(
    string CompanyName,
    decimal OfficeLatitude,
    decimal OfficeLongitude,
    int AllowedRadiusMeters,
    int MaxAccuracyMeters,
    TimeOnly WorkStartTime,
    TimeOnly WorkEndTime,
    int LateGraceMinutes,
    IReadOnlyList<int> WeekendDays,
    string TimeZoneId,
    DateTime UpdatedAtUtc,
    int CorrectionMaxDaysBack = 7);

public sealed record UpdateCompanySettingsRequest(
    string CompanyName,
    decimal OfficeLatitude,
    decimal OfficeLongitude,
    int AllowedRadiusMeters,
    int MaxAccuracyMeters,
    TimeOnly WorkStartTime,
    TimeOnly WorkEndTime,
    int LateGraceMinutes,
    IReadOnlyList<int> WeekendDays,
    string TimeZoneId,
    int CorrectionMaxDaysBack = 7);

public sealed record HolidayDto(Guid Id, DateOnly Date, string Name);

public sealed record CreateHolidayRequest(DateOnly Date, string Name);

public sealed record AttendanceAdminListDto(
    Guid Id,
    Guid UserId,
    string EmployeeName,
    string EmployeeEmail,
    DateOnly WorkDate,
    DateTime? CheckInUtc,
    DateTime? CheckOutUtc,
    int LateMinutes,
    int? WorkedMinutes,
    bool IsManuallyEdited,
    bool IsMissingCheckOut);

public sealed record AttendanceDetailDto(
    Guid Id,
    Guid UserId,
    string EmployeeName,
    string EmployeeEmail,
    DateOnly WorkDate,
    DateTime? CheckInUtc,
    DateTime? CheckOutUtc,
    decimal? CheckInLatitude,
    decimal? CheckInLongitude,
    double? CheckInAccuracyMeters,
    double? CheckInDistanceMeters,
    decimal? CheckOutLatitude,
    decimal? CheckOutLongitude,
    double? CheckOutAccuracyMeters,
    double? CheckOutDistanceMeters,
    int LateMinutes,
    int? WorkedMinutes,
    bool IsManuallyEdited,
    string? ManualEditReason,
    Guid? LastEditedById,
    DateTime? LastEditedAtUtc,
    bool IsMissingCheckOut);

public sealed record ManualEditAttendanceRequest(
    DateTime? CheckInUtc,
    DateTime? CheckOutUtc,
    string Reason);

public sealed record ManualUpsertAttendanceRequest(
    Guid UserId,
    DateOnly WorkDate,
    DateTime? CheckInUtc,
    DateTime? CheckOutUtc,
    string Reason);

public sealed record EmployeeMonthlyReportDto(
    Guid EmployeeId,
    string FullName,
    string Email,
    string? JobTitle,
    int ExpectedWorkingDays,
    int PresentDays,
    int AbsentDays,
    int LateMinutes,
    int WorkedMinutes,
    int MissingCheckOutDays);

public sealed record AuditLogDto(
    Guid Id,
    Guid? ActorId,
    string? ActorName,
    string Action,
    string Entity,
    string? EntityId,
    string? OldValue,
    string? NewValue,
    string? IpAddress,
    DateTime CreatedAtUtc);
