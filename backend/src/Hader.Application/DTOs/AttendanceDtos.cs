namespace Hader.Application.DTOs;

public sealed record CheckAttendanceRequest(
    Guid ChallengeId,
    string Signature,
    decimal Latitude,
    decimal Longitude,
    double AccuracyMeters,
    bool IsMockLocation,
    string? WifiBssid = null,
    string? BleBeaconId = null);

public sealed record OfficeGeofenceDto(
    string CompanyName,
    decimal Latitude,
    decimal Longitude,
    int AllowedRadiusMeters,
    int MaxAccuracyMeters,
    TimeOnly WorkStartTime,
    TimeOnly WorkEndTime,
    int LateGraceMinutes,
    string TimeZoneId);

public sealed record AttendanceStatusDto(
    DateTime ServerTimeUtc,
    string TimeZoneId,
    DateOnly WorkDate,
    bool IsHoliday,
    string? HolidayName,
    bool IsWeekend,
    OfficeGeofenceDto Office,
    AttendanceDto? Today);

public sealed record AttendanceDto(
    Guid Id,
    DateOnly WorkDate,
    DateTime? CheckInUtc,
    DateTime? CheckOutUtc,
    double? CheckInDistanceMeters,
    double? CheckOutDistanceMeters,
    int LateMinutes,
    int? WorkedMinutes,
    bool IsManuallyEdited,
    bool IsMissingCheckOut);

public sealed record MonthlySummaryDto(
    int Year,
    int Month,
    int ExpectedWorkingDays,
    int PresentDays,
    int AbsentDays,
    int LateMinutes,
    int WorkedMinutes,
    int MissingCheckOutDays);
