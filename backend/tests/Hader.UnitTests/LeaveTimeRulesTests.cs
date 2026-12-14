using Hader.Application.Services;
using Hader.Domain.Entities;

namespace Hader.UnitTests;

public sealed class LeaveTimeRulesTests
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
    public void CalculateLateMinutes_WithApprovedLatePermission_CancelsMatchingMinutes()
    {
        var settings = CairoSettings();
        var workDate = new DateOnly(2026, 12, 13); // Winter UTC+2 -> 09:00 local = 07:00 UTC

        // Arrives at 09:50 local (07:50 UTC) with 60-min approved permission -> 0 late minutes
        var checkInCovered = new DateTime(2026, 12, 13, 7, 50, 0, DateTimeKind.Utc);
        Assert.Equal(0, AttendanceTimeCalculator.CalculateLateMinutes(checkInCovered, workDate, settings, 60));

        // Arrives at 10:25 local (08:25 UTC) with 60-min approved permission -> 25 late minutes (past 10:15 grace)
        var checkInPartial = new DateTime(2026, 12, 13, 8, 25, 0, DateTimeKind.Utc);
        Assert.Equal(25, AttendanceTimeCalculator.CalculateLateMinutes(checkInPartial, workDate, settings, 60));
    }

    [Fact]
    public void EnumerateWorkingDays_ExcludesWeekendsAndHolidays()
    {
        var weekends = new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday };
        var holidays = new HashSet<DateOnly> { new(2026, 12, 15) };

        // Sun 13 .. Thu 17 = 5 days minus Tue 15 holiday = 4 working days
        var days = AttendanceTimeCalculator.EnumerateWorkingDays(
            new DateOnly(2026, 12, 13),
            new DateOnly(2026, 12, 19),
            weekends,
            holidays);

        Assert.Equal(4, days.Count);
        Assert.DoesNotContain(new DateOnly(2026, 12, 15), days);
        Assert.DoesNotContain(new DateOnly(2026, 12, 18), days);
    }
}
