using Hader.Application.Common;
using Hader.Domain.Enums;

namespace Hader.Application.DTOs;

public sealed record NotificationDto(
    Guid Id,
    NotificationType Type,
    string Title,
    string Body,
    string? ReferenceType,
    Guid? ReferenceId,
    bool IsRead,
    DateTime? ReadAtUtc,
    DateTime CreatedAtUtc);

public sealed record NotificationsPageDto(
    IReadOnlyList<NotificationDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    int UnreadCount);

public sealed record RegisterPushTokenRequest(
    string Token,
    DevicePlatform Platform);

public sealed record ReminderScheduleDto(
    string TimeZoneId,
    TimeOnly WorkStartTime,
    TimeOnly WorkEndTime,
    IReadOnlyList<int> WeekendDays,
    IReadOnlyList<DateOnly> HolidayDates,
    IReadOnlyList<DateOnly> ApprovedLeaveDates);
