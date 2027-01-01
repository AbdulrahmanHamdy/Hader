using FluentValidation;
using Hader.Application.DTOs;
using Hader.Application.Services;
using Hader.Domain.Enums;

namespace Hader.Application.Validators;

public static class PasswordRules
{
    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character.");
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed class RecoveryLoginRequestValidator : AbstractValidator<RecoveryLoginRequest>
{
    public RecoveryLoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
        RuleFor(x => x.RecoveryCode).NotEmpty().MaximumLength(64);
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.NewPassword).StrongPassword();
    }
}

public sealed class RegisterDeviceRequestValidator : AbstractValidator<RegisterDeviceRequest>
{
    public RegisterDeviceRequestValidator()
    {
        RuleFor(x => x.PublicKey).NotEmpty().MaximumLength(512);
        RuleFor(x => x.Platform).IsInEnum();
        RuleFor(x => x.Model).NotEmpty().MaximumLength(100);
    }
}

public sealed class VerifyChallengeRequestValidator : AbstractValidator<VerifyChallengeRequest>
{
    public VerifyChallengeRequestValidator()
    {
        RuleFor(x => x.ChallengeId).NotEmpty();
        RuleFor(x => x.Signature).NotEmpty().MaximumLength(512);
    }
}

public sealed class CheckAttendanceRequestValidator : AbstractValidator<CheckAttendanceRequest>
{
    public CheckAttendanceRequestValidator()
    {
        RuleFor(x => x.ChallengeId).NotEmpty();
        RuleFor(x => x.Signature).NotEmpty().MaximumLength(512);
        RuleFor(x => x.Latitude).InclusiveBetween(-90m, 90m);
        RuleFor(x => x.Longitude).InclusiveBetween(-180m, 180m);
        RuleFor(x => x.AccuracyMeters).GreaterThan(0).LessThanOrEqualTo(10000);
    }
}

public sealed class CreateEmployeeRequestValidator : AbstractValidator<CreateEmployeeRequest>
{
    public CreateEmployeeRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Phone).MaximumLength(30);
        RuleFor(x => x.Role).Equal(UserRole.Employee)
            .WithMessage("Company administrators can only create Employee accounts.");
        RuleFor(x => x.JobTitle).MaximumLength(100);
        RuleFor(x => x.TemporaryPassword).StrongPassword();
    }
}

public sealed class UpdateEmployeeRequestValidator : AbstractValidator<UpdateEmployeeRequest>
{
    public UpdateEmployeeRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Phone).MaximumLength(30);
        RuleFor(x => x.Role).Equal(UserRole.Employee)
            .WithMessage("Company administrators can only manage Employee accounts.");
        RuleFor(x => x.JobTitle).MaximumLength(100);
    }
}

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.TemporaryPassword).StrongPassword();
    }
}

public sealed class UpdateCompanySettingsRequestValidator : AbstractValidator<UpdateCompanySettingsRequest>
{
    public UpdateCompanySettingsRequestValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.OfficeLatitude).InclusiveBetween(-90m, 90m);
        RuleFor(x => x.OfficeLongitude).InclusiveBetween(-180m, 180m);
        RuleFor(x => x.AllowedRadiusMeters).InclusiveBetween(10, 5000);
        RuleFor(x => x.MaxAccuracyMeters).InclusiveBetween(5, 500);
        RuleFor(x => x.LateGraceMinutes).InclusiveBetween(0, 180);
        RuleFor(x => x.CorrectionMaxDaysBack).InclusiveBetween(1, 90);
        RuleFor(x => x.WorkEndTime).GreaterThan(x => x.WorkStartTime)
            .WithMessage("Work end time must be after work start time (overnight shifts are out of scope in v1).");
        RuleFor(x => x.WeekendDays).NotNull().Must(days => days.All(d => d is >= 0 and <= 6))
            .WithMessage("Weekend days must contain values between 0 (Sunday) and 6 (Saturday).");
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

public sealed class CreateHolidayRequestValidator : AbstractValidator<CreateHolidayRequest>
{
    public CreateHolidayRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
    }
}

public sealed class ManualEditAttendanceRequestValidator : AbstractValidator<ManualEditAttendanceRequest>
{
    public ManualEditAttendanceRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(5).MaximumLength(500);
        RuleFor(x => x)
            .Must(x => !x.CheckOutUtc.HasValue || x.CheckInUtc.HasValue)
            .WithMessage("Check-out cannot be set without a check-in time.");
        RuleFor(x => x)
            .Must(x => !x.CheckInUtc.HasValue || !x.CheckOutUtc.HasValue ||
                AttendanceTimeCalculator.EnsureUtc(x.CheckOutUtc.Value) >= AttendanceTimeCalculator.EnsureUtc(x.CheckInUtc.Value))
            .WithMessage("Check-out time cannot be earlier than check-in time.");
    }
}

public sealed class ManualUpsertAttendanceRequestValidator : AbstractValidator<ManualUpsertAttendanceRequest>
{
    public ManualUpsertAttendanceRequestValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(5).MaximumLength(500);
        RuleFor(x => x)
            .Must(x => !x.CheckOutUtc.HasValue || x.CheckInUtc.HasValue)
            .WithMessage("Check-out cannot be set without a check-in time.");
        RuleFor(x => x)
            .Must(x => !x.CheckInUtc.HasValue || !x.CheckOutUtc.HasValue ||
                AttendanceTimeCalculator.EnsureUtc(x.CheckOutUtc.Value) >= AttendanceTimeCalculator.EnsureUtc(x.CheckInUtc.Value))
            .WithMessage("Check-out time cannot be earlier than check-in time.");
    }
}
