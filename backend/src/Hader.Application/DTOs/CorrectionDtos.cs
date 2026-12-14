using Hader.Domain.Enums;

namespace Hader.Application.DTOs;

public sealed record CorrectionRequestDto(
    Guid Id,
    Guid UserId,
    string EmployeeName,
    string EmployeeEmail,
    Guid? AttendanceId,
    DateOnly WorkDate,
    DateTime? OriginalCheckInUtc,
    DateTime? OriginalCheckOutUtc,
    DateTime? ProposedCheckInUtc,
    DateTime? ProposedCheckOutUtc,
    string Reason,
    RequestStatus Status,
    string? RejectionReason,
    DateTime CreatedAtUtc,
    DateTime? ReviewedAtUtc);

public sealed record CreateCorrectionRequestDto(
    DateOnly WorkDate,
    DateTime? ProposedCheckInUtc,
    DateTime? ProposedCheckOutUtc,
    string Reason);
