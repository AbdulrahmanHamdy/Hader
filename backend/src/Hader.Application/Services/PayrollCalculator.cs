using Hader.Domain.Entities;
using Hader.Domain.Enums;

namespace Hader.Application.Services;

public sealed record PayrollCalculationInput(
    decimal BaseSalary,
    int ExpectedWorkingDays,
    int PresentDays,
    decimal ApprovedPaidLeaveDays,
    decimal UnpaidLeaveDays,
    int AbsentDays,
    IReadOnlyList<(int LateMinutes, int? WorkedMinutes)> AttendanceRecords,
    int CompanyGraceMinutes,
    PayrollRule Rule,
    decimal ManualBonus = 0m,
    decimal ManualDeduction = 0m);

public sealed record PayrollCalculationOutput(
    int EffectiveLateMinutes,
    int OvertimeMinutes,
    decimal LateDeduction,
    decimal AbsenceDeduction,
    decimal UnpaidLeaveDeduction,
    decimal OvertimeAmount,
    decimal NetSalary);

public static class PayrollCalculator
{
    public static PayrollCalculationOutput Calculate(PayrollCalculationInput input)
    {
        var baseSalary = Math.Max(0m, input.BaseSalary);
        var rule = input.Rule;
        var dailyDivisor = rule.DailyDivisor > 0m ? rule.DailyDivisor : 30m;
        var standardHours = rule.StandardDailyHours > 0m ? rule.StandardDailyHours : 8m;

        var dailyRate = baseSalary / dailyDivisor;
        var hourlyRate = dailyRate / standardHours;
        var minuteRate = hourlyRate / 60m;

        var totalRawLateMinutes = input.AttendanceRecords.Sum(r => Math.Max(0, r.LateMinutes));
        var effectiveLateMinutes = rule.LateDeductionMode == LateDeductionMode.GraceExcludedProportional
            ? input.AttendanceRecords.Sum(r => Math.Max(0, r.LateMinutes - Math.Max(0, input.CompanyGraceMinutes)))
            : totalRawLateMinutes;

        var standardDailyMinutes = (int)Math.Round(standardHours * 60m, MidpointRounding.AwayFromZero);
        var overtimeMinutes = 0;
        foreach (var rec in input.AttendanceRecords)
        {
            if (!rec.WorkedMinutes.HasValue)
            {
                continue;
            }

            var extra = rec.WorkedMinutes.Value - standardDailyMinutes;
            if (extra > rule.OvertimeThresholdMinutes && extra > 0)
            {
                overtimeMinutes += extra;
            }
        }

        var rawLateDeduction = rule.LateDeductionMode switch
        {
            LateDeductionMode.None => 0m,
            LateDeductionMode.PerMinuteProportional => effectiveLateMinutes * minuteRate * rule.LateDeductionValue,
            LateDeductionMode.GraceExcludedProportional => effectiveLateMinutes * minuteRate * rule.LateDeductionValue,
            LateDeductionMode.FixedPerMinute => effectiveLateMinutes * rule.LateDeductionValue,
            _ => 0m
        };

        var lateDeduction = RoundMoney(rawLateDeduction);
        var absenceDeduction = RoundMoney(Math.Max(0, input.AbsentDays) * dailyRate * rule.AbsenceDeductionFactor);
        var unpaidLeaveDeduction = RoundMoney(Math.Max(0m, input.UnpaidLeaveDays) * dailyRate * rule.UnpaidLeaveDeductionFactor);
        var overtimeAmount = RoundMoney(overtimeMinutes * minuteRate * rule.OvertimeRateMultiplier);

        var rawNet = baseSalary
            - lateDeduction
            - absenceDeduction
            - unpaidLeaveDeduction
            - Math.Max(0m, input.ManualDeduction)
            + overtimeAmount
            + Math.Max(0m, input.ManualBonus);

        var netSalary = RoundMoney(Math.Max(0m, rawNet));

        return new PayrollCalculationOutput(
            effectiveLateMinutes,
            overtimeMinutes,
            lateDeduction,
            absenceDeduction,
            unpaidLeaveDeduction,
            overtimeAmount,
            netSalary);
    }

    public static decimal RoundMoney(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
