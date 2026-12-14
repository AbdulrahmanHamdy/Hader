using Hader.Application.Services;
using Hader.Domain.Entities;
using Hader.Domain.Enums;

namespace Hader.UnitTests;

public sealed class PayrollCalculatorTests
{
    [Fact]
    public void ProportionalLate_Absence_UnpaidLeave_Overtime_And_Bonus_UsesDecimalPrecision()
    {
        // Base = 14,400 / 30 days = 480/day / 8 hrs = 60/hr / 60 mins = 1.00/min!
        var rule = new PayrollRule
        {
            DailyDivisor = 30m,
            StandardDailyHours = 8m,
            LateDeductionMode = LateDeductionMode.PerMinuteProportional,
            LateDeductionValue = 1m,
            AbsenceDeductionFactor = 1m,
            UnpaidLeaveDeductionFactor = 1m,
            OvertimeThresholdMinutes = 30,
            OvertimeRateMultiplier = 1.5m
        };

        var result = PayrollCalculator.Calculate(new PayrollCalculationInput(
            BaseSalary: 14400m,
            ExpectedWorkingDays: 22,
            PresentDays: 19,
            ApprovedPaidLeaveDays: 1m,
            UnpaidLeaveDays: 1m,
            AbsentDays: 1,
            AttendanceRecords:
            [
                (25, 480),  // 25 late mins, no OT
                (0, 540),   // 60 extra mins (> 30 threshold) => 60 OT mins * 1.00 * 1.5 = 90.00
                (0, 500)    // 20 extra mins (<= 30 threshold) => 0 OT
            ],
            CompanyGraceMinutes: 15,
            Rule: rule,
            ManualBonus: 200m,
            ManualDeduction: 50m));

        Assert.Equal(25, result.EffectiveLateMinutes);
        Assert.Equal(60, result.OvertimeMinutes);
        Assert.Equal(25.00m, result.LateDeduction);
        Assert.Equal(480.00m, result.AbsenceDeduction);
        Assert.Equal(480.00m, result.UnpaidLeaveDeduction);
        Assert.Equal(90.00m, result.OvertimeAmount);
        // 14400 - 25 - 480 - 480 - 50 + 90 + 200 = 13655.00
        Assert.Equal(13655.00m, result.NetSalary);
    }

    [Fact]
    public void GraceExcludedProportional_SubtractsCompanyGracePerRecord()
    {
        var rule = new PayrollRule
        {
            DailyDivisor = 30m,
            StandardDailyHours = 8m,
            LateDeductionMode = LateDeductionMode.GraceExcludedProportional,
            LateDeductionValue = 1m
        };

        var result = PayrollCalculator.Calculate(new PayrollCalculationInput(
            BaseSalary: 14400m,
            ExpectedWorkingDays: 20,
            PresentDays: 20,
            ApprovedPaidLeaveDays: 0m,
            UnpaidLeaveDays: 0m,
            AbsentDays: 0,
            AttendanceRecords: [(25, 480), (10, 480)],
            CompanyGraceMinutes: 15,
            Rule: rule));

        Assert.Equal(10, result.EffectiveLateMinutes);
        Assert.Equal(10.00m, result.LateDeduction);
        Assert.Equal(14390.00m, result.NetSalary);
    }

    [Fact]
    public void FixedPerMinute_And_None_ModesWorkAndNetNeverGoesNegative()
    {
        var fixedRule = new PayrollRule
        {
            DailyDivisor = 30m,
            StandardDailyHours = 8m,
            LateDeductionMode = LateDeductionMode.FixedPerMinute,
            LateDeductionValue = 10m
        };

        var fixedRes = PayrollCalculator.Calculate(new PayrollCalculationInput(
            BaseSalary: 500m,
            ExpectedWorkingDays: 20,
            PresentDays: 1,
            ApprovedPaidLeaveDays: 0m,
            UnpaidLeaveDays: 0m,
            AbsentDays: 0,
            AttendanceRecords: [(100, 480)],
            CompanyGraceMinutes: 15,
            Rule: fixedRule));

        Assert.Equal(1000.00m, fixedRes.LateDeduction);
        Assert.Equal(0.00m, fixedRes.NetSalary);

        fixedRule.LateDeductionMode = LateDeductionMode.None;
        var noneRes = PayrollCalculator.Calculate(new PayrollCalculationInput(
            BaseSalary: 500m,
            ExpectedWorkingDays: 20,
            PresentDays: 1,
            ApprovedPaidLeaveDays: 0m,
            UnpaidLeaveDays: 0m,
            AbsentDays: 0,
            AttendanceRecords: [(100, 480)],
            CompanyGraceMinutes: 15,
            Rule: fixedRule));

        Assert.Equal(0.00m, noneRes.LateDeduction);
        Assert.Equal(500.00m, noneRes.NetSalary);
    }
}
