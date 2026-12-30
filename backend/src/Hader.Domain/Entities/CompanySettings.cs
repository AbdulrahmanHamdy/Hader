namespace Hader.Domain.Entities;

public sealed class CompanySettings
{
    public int Id { get; set; }
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public string CompanyName { get; set; } = "Hader Company";
    public decimal OfficeLatitude { get; set; } = 30.044420m;
    public decimal OfficeLongitude { get; set; } = 31.235712m;
    public int AllowedRadiusMeters { get; set; } = 100;
    public int MaxAccuracyMeters { get; set; } = 50;
    public TimeOnly WorkStartTime { get; set; } = new(9, 0);
    public TimeOnly WorkEndTime { get; set; } = new(17, 0);
    public int LateGraceMinutes { get; set; } = 15;
    /// <summary>
    /// Comma-separated System.DayOfWeek numeric values (default: "5,6" for Friday &amp; Saturday).
    /// </summary>
    public string WeekendDays { get; set; } = "5,6";
    public string TimeZoneId { get; set; } = "Africa/Cairo";
    public int CorrectionMaxDaysBack { get; set; } = 7;
    public DateTime UpdatedAtUtc { get; set; }

    public IReadOnlySet<DayOfWeek> GetWeekendDaySet()
    {
        var set = new HashSet<DayOfWeek>();
        if (string.IsNullOrWhiteSpace(WeekendDays))
        {
            return set;
        }

        foreach (var part in WeekendDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(part, out var dayInt) && Enum.IsDefined(typeof(DayOfWeek), dayInt))
            {
                set.Add((DayOfWeek)dayInt);
            }
        }

        return set;
    }
}

public sealed class Holiday
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public DateOnly Date { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}
