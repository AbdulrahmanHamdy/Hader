using FluentValidation;
using Hader.Application.DTOs;

namespace Hader.Application.Validators;

public sealed class UpdatePayrollRuleRequestValidator : AbstractValidator<UpdatePayrollRuleRequest>
{
    public UpdatePayrollRuleRequestValidator()
    {
        RuleFor(x => x.DailyDivisor).GreaterThan(0m).LessThanOrEqualTo(366m);
        RuleFor(x => x.StandardDailyHours).GreaterThan(0m).LessThanOrEqualTo(24m);
        RuleFor(x => x.LateDeductionMode).IsInEnum();
        RuleFor(x => x.LateDeductionValue).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(10000m);
        RuleFor(x => x.AbsenceDeductionFactor).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(10m);
        RuleFor(x => x.UnpaidLeaveDeductionFactor).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(10m);
        RuleFor(x => x.OvertimeThresholdMinutes).InclusiveBetween(0, 720);
        RuleFor(x => x.OvertimeRateMultiplier).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(10m);
    }
}

public sealed class SetSalaryProfileRequestValidator : AbstractValidator<SetSalaryProfileRequest>
{
    public SetSalaryProfileRequestValidator()
    {
        RuleFor(x => x.BaseSalary).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(100_000_000m);
        RuleFor(x => x.Currency).NotEmpty().MaximumLength(10);
    }
}

public sealed class AdjustPayrollItemRequestValidator : AbstractValidator<AdjustPayrollItemRequest>
{
    public AdjustPayrollItemRequestValidator()
    {
        RuleFor(x => x.ManualBonus).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(100_000_000m);
        RuleFor(x => x.ManualDeduction).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(100_000_000m);
        RuleFor(x => x.Reason)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(500)
            .When(x => x.ManualBonus > 0m || x.ManualDeduction > 0m)
            .WithMessage("A reason is required when setting a manual bonus or deduction.");
    }
}
