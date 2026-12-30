using FluentValidation;
using Hader.Application.DTOs;

namespace Hader.Application.Validators;

public sealed class UpdateCompanyProfileRequestValidator : AbstractValidator<UpdateCompanyProfileRequest>
{
    public UpdateCompanyProfileRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.LegalName).MaximumLength(200);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Phone).MaximumLength(30);
        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.Industry).MaximumLength(100);
    }
}

public sealed class CompanyStatusChangeRequestValidator : AbstractValidator<CompanyStatusChangeRequest>
{
    public CompanyStatusChangeRequestValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}

public sealed class UpdateCompanyAdminRequestValidator : AbstractValidator<UpdateCompanyAdminRequest>
{
    public UpdateCompanyAdminRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Phone).MaximumLength(30);
    }
}

public sealed class PlatformResetAdminPasswordRequestValidator : AbstractValidator<PlatformResetAdminPasswordRequest>
{
    public PlatformResetAdminPasswordRequestValidator()
    {
        When(x => !string.IsNullOrWhiteSpace(x.TemporaryPassword), () =>
        {
            RuleFor(x => x.TemporaryPassword!).StrongPassword();
        });
    }
}
