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
