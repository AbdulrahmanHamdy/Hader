namespace Hader.Domain.Entities;

public sealed class Attendance
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public DateOnly WorkDate { get; set; }
    public DateTime? CheckInUtc { get; set; }
    public DateTime? CheckOutUtc { get; set; }

    public decimal? CheckInLatitude { get; set; }
    public decimal? CheckInLongitude { get; set; }
    public double? CheckInAccuracyMeters { get; set; }
    public double? CheckInDistanceMeters { get; set; }

    public decimal? CheckOutLatitude { get; set; }
    public decimal? CheckOutLongitude { get; set; }
    public double? CheckOutAccuracyMeters { get; set; }
    public double? CheckOutDistanceMeters { get; set; }

    public int LateMinutes { get; set; }
    public int? WorkedMinutes { get; set; }

    public bool IsManuallyEdited { get; set; }
    public string? ManualEditReason { get; set; }
    public Guid? LastEditedById { get; set; }
    public User? LastEditedBy { get; set; }
    public DateTime? LastEditedAtUtc { get; set; }
}

public sealed class AuditLog
{
    public Guid Id { get; set; }
    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid? ActorId { get; set; }
    public User? Actor { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Entity { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
