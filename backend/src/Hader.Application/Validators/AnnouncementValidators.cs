using FluentValidation;
using Hader.Application.DTOs;

namespace Hader.Application.Validators;

public sealed class CreateAnnouncementRequestValidator : AbstractValidator<CreateAnnouncementRequest>
{
    public CreateAnnouncementRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MinimumLength(2).MaximumLength(200);
        RuleFor(x => x.Body).NotEmpty().MinimumLength(2).MaximumLength(4000);
    }
}

public sealed class UpdateAnnouncementRequestValidator : AbstractValidator<UpdateAnnouncementRequest>
{
    public UpdateAnnouncementRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MinimumLength(2).MaximumLength(200);
        RuleFor(x => x.Body).NotEmpty().MinimumLength(2).MaximumLength(4000);
    }
}
