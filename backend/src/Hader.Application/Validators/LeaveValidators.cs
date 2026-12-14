using FluentValidation;
using Hader.Application.DTOs;
using Hader.Domain.Enums;

namespace Hader.Application.Validators;

public sealed class CreateLeaveRequestValidator : AbstractValidator<CreateLeaveRequestDto>
{
    public CreateLeaveRequestValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(3).MaximumLength(500);
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .WithMessage("End date cannot be earlier than start date.");

        RuleFor(x => x)
            .Must(x => x.StartDate.Year == x.EndDate.Year)
            .WithMessage("Leave request dates must be within the same calendar year.");

        When(x => x.Type is LeaveType.LateArrivalPermission or LeaveType.EarlyExitPermission, () =>
        {
            RuleFor(x => x.EndDate)
                .Equal(x => x.StartDate)
                .WithMessage("Permission requests must be for a single date.");

            RuleFor(x => x.PermissionMinutes)
                .NotNull()
                .InclusiveBetween(1, 480)
                .WithMessage("Permission duration must be between 1 and 480 minutes.");
        });
    }
}

public sealed class RejectRequestValidator : AbstractValidator<RejectRequestDto>
{
    public RejectRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(3).MaximumLength(500);
    }
}

public sealed class SetLeaveBalanceRequestValidator : AbstractValidator<SetLeaveBalanceRequest>
{
    public SetLeaveBalanceRequestValidator()
    {
        RuleFor(x => x.AnnualTotalDays).InclusiveBetween(0m, 365m);
        RuleFor(x => x.SickTotalDays).InclusiveBetween(0m, 365m);
    }
}
