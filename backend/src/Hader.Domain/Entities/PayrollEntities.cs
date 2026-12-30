using Hader.Domain.Enums;

namespace Hader.Domain.Entities;

public sealed class SalaryProfile
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public decimal BaseSalary { get; set; }
    public string Currency { get; set; } = "EGP";
    public DateOnly EffectiveFrom { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public int Version { get; set; }
}

public sealed class PayrollRule
{
    public int Id { get; set; }
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public decimal DailyDivisor { get; set; } = 30.0000m;
    public decimal StandardDailyHours { get; set; } = 8.00m;
    public LateDeductionMode LateDeductionMode { get; set; } = LateDeductionMode.PerMinuteProportional;
    public decimal LateDeductionValue { get; set; } = 1.0000m;
    public decimal AbsenceDeductionFactor { get; set; } = 1.0000m;
    public decimal UnpaidLeaveDeductionFactor { get; set; } = 1.0000m;
    public int OvertimeThresholdMinutes { get; set; } = 30;
    public decimal OvertimeRateMultiplier { get; set; } = 1.5000m;
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class PayrollRun
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public int Year { get; set; }
    public int Month { get; set; }
    public PayrollRunStatus Status { get; set; } = PayrollRunStatus.Draft;
    public string RulesSnapshotJson { get; set; } = "{}";
    public Guid GeneratedById { get; set; }
    public User GeneratedBy { get; set; } = null!;
    public DateTime GeneratedAtUtc { get; set; }
    public Guid? LockedById { get; set; }
    public User? LockedBy { get; set; }
    public DateTime? LockedAtUtc { get; set; }
    public int Version { get; set; }

    public ICollection<PayrollItem> Items { get; set; } = [];
}

public sealed class PayrollItem
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public Guid PayrollRunId { get; set; }
    public PayrollRun PayrollRun { get; set; } = null!;
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string CurrencySnapshot { get; set; } = "EGP";
    public decimal BaseSalarySnapshot { get; set; }
    public int ExpectedWorkingDays { get; set; }
    public int PresentDays { get; set; }
    public decimal ApprovedPaidLeaveDays { get; set; }
    public decimal UnpaidLeaveDays { get; set; }
    public int AbsentDays { get; set; }
    public int EffectiveLateMinutes { get; set; }
    public int OvertimeMinutes { get; set; }
    public decimal LateDeduction { get; set; }
    public decimal AbsenceDeduction { get; set; }
    public decimal UnpaidLeaveDeduction { get; set; }
    public decimal OvertimeAmount { get; set; }
    public decimal ManualBonus { get; set; }
    public decimal ManualDeduction { get; set; }
    public string? ManualAdjustmentReason { get; set; }
    public decimal NetSalary { get; set; }
    public int Version { get; set; }
}
