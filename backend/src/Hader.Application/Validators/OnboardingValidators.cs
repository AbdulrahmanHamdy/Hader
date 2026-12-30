using FluentValidation;
using Hader.Application.DTOs;
using Hader.Application.Services;

namespace Hader.Application.Validators;

public sealed class PublicCompanyRegistrationRequestValidator : AbstractValidator<PublicCompanyRegistrationRequest>
{
    public PublicCompanyRegistrationRequestValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.LegalName).MaximumLength(200);
        RuleFor(x => x.CompanyEmail).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.CompanyPhone).MaximumLength(30);
        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.Industry).MaximumLength(100);
        RuleFor(x => x.Notes).MaximumLength(1000);

        RuleFor(x => x.PrimaryAdminName).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.PrimaryAdminEmail).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.PrimaryAdminPhone).MaximumLength(30);

        RuleFor(x => x.SecondaryAdminName).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.SecondaryAdminEmail).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.SecondaryAdminPhone).MaximumLength(30);

        RuleFor(x => x)
            .Must(x => !string.Equals(
                x.PrimaryAdminEmail.Trim(),
                x.SecondaryAdminEmail.Trim(),
                StringComparison.OrdinalIgnoreCase))
            .WithMessage("Primary and secondary administrators must have distinct email addresses.");
    }
}

public sealed class CompanyAdminProvisionInputValidator : AbstractValidator<CompanyAdminProvisionInput>
{
    public CompanyAdminProvisionInputValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Phone).MaximumLength(30);
        When(x => !string.IsNullOrWhiteSpace(x.TemporaryPassword), () =>
        {
            RuleFor(x => x.TemporaryPassword!).StrongPassword();
        });
    }
}

public sealed class ManualCreateCompanyRequestValidator : AbstractValidator<ManualCreateCompanyRequest>
{
    public ManualCreateCompanyRequestValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.LegalName).MaximumLength(200);
        RuleFor(x => x.CompanyEmail).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.CompanyPhone).MaximumLength(30);
        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.Industry).MaximumLength(100);
        RuleFor(x => x.PrimaryAdmin).NotNull().SetValidator(new CompanyAdminProvisionInputValidator());
        RuleFor(x => x.SecondaryAdmin).NotNull().SetValidator(new CompanyAdminProvisionInputValidator());
        RuleFor(x => x)
            .Must(x => !string.Equals(
                x.PrimaryAdmin.Email.Trim(),
                x.SecondaryAdmin.Email.Trim(),
                StringComparison.OrdinalIgnoreCase))
            .WithMessage("Primary and secondary administrators must have distinct email addresses.");
        RuleFor(x => x.TimeZoneId).NotEmpty().Must(id =>
        {
            try
            {
                AttendanceTimeCalculator.ResolveTimeZone(id);
                return true;
            }
            catch
            {
                return false;
            }
        }).WithMessage("Invalid TimeZoneId.");
    }
}

public sealed class ApproveRegistrationRequestValidator : AbstractValidator<ApproveRegistrationRequest>
{
    public ApproveRegistrationRequestValidator()
    {
        When(x => !string.IsNullOrWhiteSpace(x.PrimaryAdminTemporaryPassword), () =>
        {
            RuleFor(x => x.PrimaryAdminTemporaryPassword!).StrongPassword();
        });
        When(x => !string.IsNullOrWhiteSpace(x.SecondaryAdminTemporaryPassword), () =>
        {
            RuleFor(x => x.SecondaryAdminTemporaryPassword!).StrongPassword();
        });
        RuleFor(x => x.TimeZoneId).NotEmpty().Must(id =>
        {
            try
            {
                AttendanceTimeCalculator.ResolveTimeZone(id);
                return true;
            }
            catch
            {
                return false;
            }
        }).WithMessage("Invalid TimeZoneId.");
    }
}
