using FluentValidation;
using Hader.Application.DTOs;

namespace Hader.Application.Validators;

public sealed class CreateCorrectionRequestValidator : AbstractValidator<CreateCorrectionRequestDto>
{
    public CreateCorrectionRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(5).MaximumLength(500);
        RuleFor(x => x)
            .Must(x => x.ProposedCheckInUtc.HasValue || x.ProposedCheckOutUtc.HasValue)
            .WithMessage("At least one proposed check-in or check-out time is required.");

        RuleFor(x => x)
            .Must(x => !x.ProposedCheckInUtc.HasValue || !x.ProposedCheckOutUtc.HasValue ||
                       x.ProposedCheckOutUtc.Value >= x.ProposedCheckInUtc.Value)
            .WithMessage("Proposed check-out time cannot be earlier than check-in time.");
    }
}
