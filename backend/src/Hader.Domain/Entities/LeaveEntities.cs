using Hader.Domain.Enums;

namespace Hader.Domain.Entities;

public sealed class LeaveRequest
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public LeaveType Type { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int? PermissionMinutes { get; set; }
    public decimal DeductedDays { get; set; }
    public string Reason { get; set; } = string.Empty;

    public string? AttachmentPath { get; set; }
    public string? AttachmentFileName { get; set; }
    public string? AttachmentContentType { get; set; }

    public Guid? ReviewedById { get; set; }
    public User? ReviewedBy { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? RejectionReason { get; set; }

    public Guid? CancelledById { get; set; }
    public User? CancelledBy { get; set; }
    public DateTime? CancelledAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public int Version { get; set; } = 1;
}

public sealed class LeaveBalance
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public int Year { get; set; }
    public decimal AnnualTotalDays { get; set; }
    public decimal AnnualUsedDays { get; set; }
    public decimal SickTotalDays { get; set; }
    public decimal SickUsedDays { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public int Version { get; set; } = 1;
}
