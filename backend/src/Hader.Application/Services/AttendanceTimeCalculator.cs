using Hader.Domain.Entities;

namespace Hader.Application.Services;

public static class AttendanceTimeCalculator
{
    /// <summary>
    /// Normalizes incoming or persisted <see cref="DateTime"/> values to UTC without
    /// mis-shifting values whose <see cref="DateTimeKind"/> is <see cref="DateTimeKind.Local"/>.
    /// </summary>
    public static DateTime EnsureUtc(DateTime timestamp) => timestamp.Kind switch
    {
        DateTimeKind.Utc => timestamp,
        DateTimeKind.Local => timestamp.ToUniversalTime(),
        _ => DateTime.SpecifyKind(timestamp, DateTimeKind.Utc)
    };

    public static DateTime? EnsureUtc(DateTime? timestamp) =>
        timestamp.HasValue ? EnsureUtc(timestamp.Value) : null;

    public static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        }

        return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
    }

    public static DateOnly GetWorkDate(DateTime utcTimestamp, string timeZoneId)
    {
        var utc = EnsureUtc(utcTimestamp);
        var tz = ResolveTimeZone(timeZoneId);
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
        return DateOnly.FromDateTime(local);
    }

    public static DateTime ConvertLocalToUtcSafe(DateOnly date, TimeOnly time, TimeZoneInfo tz)
    {
        var local = DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Unspecified);
        if (tz.IsInvalidTime(local))
        {
            // Advance past DST spring-forward gap
            local = local.AddHours(1);
        }

        return TimeZoneInfo.ConvertTimeToUtc(local, tz);
    }

    public static int CalculateLateMinutes(
        DateTime checkInUtc,
        DateOnly workDate,
        CompanySettings settings,
        int approvedLatePermissionMinutes = 0)
    {
        var tz = ResolveTimeZone(settings.TimeZoneId);
        var utcCheckIn = EnsureUtc(checkInUtc);
        var shiftStartUtc = ConvertLocalToUtcSafe(workDate, settings.WorkStartTime, tz);
        var effectiveStartUtc = shiftStartUtc.AddMinutes(Math.Max(0, approvedLatePermissionMinutes));
        var graceDeadlineUtc = effectiveStartUtc.AddMinutes(settings.LateGraceMinutes);

        if (utcCheckIn <= graceDeadlineUtc)
        {
            return 0;
        }

        return (int)Math.Floor((utcCheckIn - effectiveStartUtc).TotalMinutes);
    }

    public static int? CalculateWorkedMinutes(DateTime? checkInUtc, DateTime? checkOutUtc)
    {
        if (!checkInUtc.HasValue || !checkOutUtc.HasValue)
        {
            return null;
        }

        var utcIn = EnsureUtc(checkInUtc.Value);
        var utcOut = EnsureUtc(checkOutUtc.Value);

        if (utcOut < utcIn)
        {
            return null;
        }

        return (int)Math.Floor((utcOut - utcIn).TotalMinutes);
    }

    public static int CountExpectedWorkingDays(
        DateOnly fromDate,
        DateOnly toDate,
        IReadOnlySet<DayOfWeek> weekendDays,
        IReadOnlySet<DateOnly> holidayDates)
    {
        if (toDate < fromDate)
        {
            return 0;
        }

        var count = 0;
        for (var day = fromDate; day <= toDate; day = day.AddDays(1))
        {
            if (weekendDays.Contains(day.DayOfWeek) || holidayDates.Contains(day))
            {
                continue;
            }

            count++;
        }

        return count;
    }

    public static HashSet<DateOnly> EnumerateWorkingDays(
        DateOnly fromDate,
        DateOnly toDate,
        IReadOnlySet<DayOfWeek> weekendDays,
        IReadOnlySet<DateOnly> holidayDates)
    {
        var set = new HashSet<DateOnly>();
        if (toDate < fromDate)
        {
            return set;
        }

        for (var day = fromDate; day <= toDate; day = day.AddDays(1))
        {
            if (!weekendDays.Contains(day.DayOfWeek) && !holidayDates.Contains(day))
            {
                set.Add(day);
            }
        }

        return set;
    }
}
