using Hader.Application.Services;
using Hader.Domain.Entities;

namespace Hader.UnitTests;

public sealed class AttendanceTimeCalculatorTests
{
    private static CompanySettings CairoSettings() => new()
    {
        Id = 1,
        WorkStartTime = new TimeOnly(9, 0),
        WorkEndTime = new TimeOnly(17, 0),
        LateGraceMinutes = 15,
        WeekendDays = "5,6",
        TimeZoneId = "Africa/Cairo"
    };

    [Fact]
    public void GetWorkDate_AcrossUtcMidnight_UsesCompanyTimezone()
    {
        // 2026-01-10 22:30 UTC is 2026-01-11 00:30 in Africa/Cairo (UTC+2)
        var utc = new DateTime(2026, 1, 10, 22, 30, 0, DateTimeKind.Utc);
        var workDate = AttendanceTimeCalculator.GetWorkDate(utc, "Africa/Cairo");
        Assert.Equal(new DateOnly(2026, 1, 11), workDate);
    }

    [Fact]
    public void CalculateLateMinutes_WithinGrace_ReturnsZero()
    {
        var settings = CairoSettings();
        var workDate = new DateOnly(2026, 1, 11); // Winter: UTC+2 -> 09:15 local = 07:15 UTC
        var checkInUtc = new DateTime(2026, 1, 11, 7, 15, 0, DateTimeKind.Utc);

        var late = AttendanceTimeCalculator.CalculateLateMinutes(checkInUtc, workDate, settings);
        Assert.Equal(0, late);
    }

    [Fact]
    public void CalculateLateMinutes_AfterGrace_ReturnsMinutesAfterWorkStart()
    {
        var settings = CairoSettings();
        var workDate = new DateOnly(2026, 1, 11); // Winter: UTC+2 -> 09:20 local = 07:20 UTC
        var checkInUtc = new DateTime(2026, 1, 11, 7, 20, 0, DateTimeKind.Utc);

        var late = AttendanceTimeCalculator.CalculateLateMinutes(checkInUtc, workDate, settings);
        Assert.Equal(20, late);
    }

    [Fact]
    public void CalculateLateMinutes_DuringEgyptSummerDst_HandlesUtcPlus3()
    {
        var settings = CairoSettings();
        var summerDate = new DateOnly(2026, 7, 15); // Egypt DST: UTC+3 -> 09:00 local = 06:00 UTC
        var checkInOnTimeUtc = new DateTime(2026, 7, 15, 6, 10, 0, DateTimeKind.Utc);
        var checkInLateUtc = new DateTime(2026, 7, 15, 6, 25, 0, DateTimeKind.Utc);

        Assert.Equal(0, AttendanceTimeCalculator.CalculateLateMinutes(checkInOnTimeUtc, summerDate, settings));
        Assert.Equal(25, AttendanceTimeCalculator.CalculateLateMinutes(checkInLateUtc, summerDate, settings));
    }

    [Fact]
    public void CairoWinter_1235Utc_ConvertsTo_1435Cairo_AndCalculatesWorkDateAndLateness()
    {
        var settings = CairoSettings();
        // 2027-01-01 12:35 UTC == 14:35 Africa/Cairo (UTC+2); shift starts 09:00 Cairo (07:00 UTC) -> 335 min late
        var checkInUtc = new DateTime(2027, 1, 1, 12, 35, 0, DateTimeKind.Utc);
        var cairoTz = AttendanceTimeCalculator.ResolveTimeZone("Africa/Cairo");
        var cairoLocal = TimeZoneInfo.ConvertTimeFromUtc(checkInUtc, cairoTz);

        Assert.Equal(new DateTime(2027, 1, 1, 14, 35, 0), cairoLocal);
        var workDate = AttendanceTimeCalculator.GetWorkDate(checkInUtc, "Africa/Cairo");
        Assert.Equal(new DateOnly(2027, 1, 1), workDate);
        Assert.Equal(335, AttendanceTimeCalculator.CalculateLateMinutes(checkInUtc, workDate, settings));
    }

    [Fact]
    public void EgyptDst_SpringForwardAndFallBackTransitions_HandledCorrectly()
    {
        var settings = CairoSettings();
        var cairoTz = AttendanceTimeCalculator.ResolveTimeZone("Africa/Cairo");

        // Egypt DST 2026 spring-forward: last Friday of April (2026-04-24 00:00 -> 01:00, UTC+2 -> UTC+3)
        var beforeSpringUtc = new DateTime(2026, 4, 23, 21, 59, 0, DateTimeKind.Utc); // 2026-04-23 23:59 +02
        var atSpringUtc = new DateTime(2026, 4, 23, 22, 0, 0, DateTimeKind.Utc);     // 2026-04-24 01:00 +03

        Assert.Equal(new DateOnly(2026, 4, 23), AttendanceTimeCalculator.GetWorkDate(beforeSpringUtc, "Africa/Cairo"));
        Assert.Equal(new DateOnly(2026, 4, 24), AttendanceTimeCalculator.GetWorkDate(atSpringUtc, "Africa/Cairo"));

        // Invalid wall-clock 00:30 on spring-forward advances safely past gap
        var safeSpringStartUtc = AttendanceTimeCalculator.ConvertLocalToUtcSafe(
            new DateOnly(2026, 4, 24), new TimeOnly(0, 30), cairoTz);
        Assert.Equal(DateTimeKind.Utc, safeSpringStartUtc.Kind);
        Assert.False(cairoTz.IsInvalidTime(TimeZoneInfo.ConvertTimeFromUtc(safeSpringStartUtc, cairoTz)));

        // Egypt DST 2026 fall-back: last Thursday of October (2026-10-29 24:00 -> 23:00, UTC+3 -> UTC+2)
        // Next morning 2026-10-30 09:00 Cairo is UTC+2 => 07:00 UTC (15m late at 07:15 -> within grace; 07:20 -> 20m late)
        var fallNextDayOnTimeUtc = new DateTime(2026, 10, 30, 7, 15, 0, DateTimeKind.Utc);
        var fallNextDayLateUtc = new DateTime(2026, 10, 30, 7, 20, 0, DateTimeKind.Utc);
        Assert.Equal(0, AttendanceTimeCalculator.CalculateLateMinutes(fallNextDayOnTimeUtc, new DateOnly(2026, 10, 30), settings));
        Assert.Equal(20, AttendanceTimeCalculator.CalculateLateMinutes(fallNextDayLateUtc, new DateOnly(2026, 10, 30), settings));
    }

    [Fact]
    public void EnsureUtc_PreservesOffsetOnLocalAndTagsUnspecifiedAsUtc()
    {
        var unspecified = new DateTime(2027, 1, 1, 12, 35, 0, DateTimeKind.Unspecified);
        var utc = AttendanceTimeCalculator.EnsureUtc(unspecified);
        Assert.Equal(DateTimeKind.Utc, utc.Kind);
        Assert.Equal(new DateTime(2027, 1, 1, 12, 35, 0, DateTimeKind.Utc), utc);

        var local = new DateTime(2027, 1, 1, 12, 35, 0, DateTimeKind.Local);
        var converted = AttendanceTimeCalculator.EnsureUtc(local);
        Assert.Equal(DateTimeKind.Utc, converted.Kind);
        Assert.Equal(local.ToUniversalTime(), converted);
    }

    [Fact]
    public void CountExpectedWorkingDays_ExcludesWeekendsAndHolidays()
    {
        // Sun 2026-12-06 to Thu 2026-12-10 = 5 weekdays, 1 holiday -> 4 working days
        var weekends = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday };
        var holidays = new HashSet<DateOnly> { new(2026, 12, 8) };

        var count = AttendanceTimeCalculator.CountExpectedWorkingDays(
            new DateOnly(2026, 12, 6),
            new DateOnly(2026, 12, 12), // includes Fri 11 & Sat 12
            weekends,
            holidays);

        Assert.Equal(4, count);
    }
}
