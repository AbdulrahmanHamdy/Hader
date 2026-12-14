using Hader.Domain.Enums;

namespace Hader.Application.DTOs;

public sealed record PayrollRuleDto(
    decimal DailyDivisor,
    decimal StandardDailyHours,
    LateDeductionMode LateDeductionMode,
    decimal LateDeductionValue,
    decimal AbsenceDeductionFactor,
    decimal UnpaidLeaveDeductionFactor,
    int OvertimeThresholdMinutes,
    decimal OvertimeRateMultiplier,
    DateTime UpdatedAtUtc);

public sealed record UpdatePayrollRuleRequest(
    decimal DailyDivisor,
    decimal StandardDailyHours,
    LateDeductionMode LateDeductionMode,
    decimal LateDeductionValue,
    decimal AbsenceDeductionFactor,
    decimal UnpaidLeaveDeductionFactor,
    int OvertimeThresholdMinutes,
    decimal OvertimeRateMultiplier);

public sealed record SalaryProfileDto(
    Guid UserId,
    string EmployeeName,
    string EmployeeEmail,
    string? JobTitle,
    decimal BaseSalary,
    string Currency,
    DateOnly? EffectiveFrom,
    DateTime? UpdatedAtUtc);

public sealed record SetSalaryProfileRequest(
    decimal BaseSalary,
    string Currency,
    DateOnly EffectiveFrom);

public sealed record PayrollItemDto(
    Guid Id,
    Guid UserId,
    string EmployeeName,
    string EmployeeEmail,
    string? JobTitle,
    int Year,
    int Month,
    PayrollRunStatus RunStatus,
    string Currency,
    decimal BaseSalary,
    int ExpectedWorkingDays,
    int PresentDays,
    decimal ApprovedPaidLeaveDays,
    decimal UnpaidLeaveDays,
    int AbsentDays,
    int EffectiveLateMinutes,
    int OvertimeMinutes,
    decimal LateDeduction,
    decimal AbsenceDeduction,
    decimal UnpaidLeaveDeduction,
    decimal OvertimeAmount,
    decimal ManualBonus,
    decimal ManualDeduction,
    string? ManualAdjustmentReason,
    decimal NetSalary);

public sealed record PayrollRunDto(
    Guid Id,
    int Year,
    int Month,
    PayrollRunStatus Status,
    PayrollRuleDto RulesSnapshot,
    DateTime GeneratedAtUtc,
    DateTime? LockedAtUtc,
    IReadOnlyList<PayrollItemDto> Items);

public sealed record AdjustPayrollItemRequest(
    decimal ManualBonus,
    decimal ManualDeduction,
    string? Reason);
