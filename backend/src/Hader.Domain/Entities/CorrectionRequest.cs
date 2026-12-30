using Hader.Domain.Enums;

namespace Hader.Domain.Entities;

public sealed class CorrectionRequest
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid? AttendanceId { get; set; }
    public Attendance? Attendance { get; set; }
    public DateOnly WorkDate { get; set; }

    public DateTime? OriginalCheckInUtc { get; set; }
    public DateTime? OriginalCheckOutUtc { get; set; }
    public DateTime? ProposedCheckInUtc { get; set; }
    public DateTime? ProposedCheckOutUtc { get; set; }

    public string Reason { get; set; } = string.Empty;
    public RequestStatus Status { get; set; } = RequestStatus.Pending;

    public Guid? ReviewedById { get; set; }
    public User? ReviewedBy { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? RejectionReason { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public int Version { get; set; } = 1;
}
