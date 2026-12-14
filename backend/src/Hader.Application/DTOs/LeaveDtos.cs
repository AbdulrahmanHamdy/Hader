using Hader.Domain.Enums;

namespace Hader.Application.DTOs;

public sealed record LeaveBalanceDto(
    Guid UserId,
    string EmployeeName,
    string EmployeeEmail,
    int Year,
    decimal AnnualTotalDays,
    decimal AnnualUsedDays,
    decimal AnnualRemainingDays,
    decimal SickTotalDays,
    decimal SickUsedDays,
    decimal SickRemainingDays);

public sealed record LeaveRequestDto(
    Guid Id,
    Guid UserId,
    string EmployeeName,
    string EmployeeEmail,
    LeaveType Type,
    RequestStatus Status,
    DateOnly StartDate,
    DateOnly EndDate,
    int? PermissionMinutes,
    decimal DeductedDays,
    string Reason,
    bool HasAttachment,
    string? AttachmentFileName,
    string? RejectionReason,
    DateTime CreatedAtUtc,
    DateTime? ReviewedAtUtc);

public sealed record CreateLeaveRequestDto(
    LeaveType Type,
    DateOnly StartDate,
    DateOnly EndDate,
    int? PermissionMinutes,
    string Reason);

public sealed record RejectRequestDto(string Reason);

public sealed record CancelApprovedLeaveDto(string? Reason);

public sealed record SetLeaveBalanceRequest(
    decimal AnnualTotalDays,
    decimal SickTotalDays);
