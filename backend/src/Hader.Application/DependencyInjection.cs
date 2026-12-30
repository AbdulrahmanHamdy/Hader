using FluentValidation;
using Hader.Application.Presence;
using Hader.Application.Services;
using Hader.Application.Validators;
using Microsoft.Extensions.DependencyInjection;

namespace Hader.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();
        services.AddScoped<IPresenceVerifier, GpsGeofenceVerifier>();
        services.AddScoped<AuthService>();
        services.AddScoped<AttendanceService>();
        services.AddScoped<AdminService>();
        services.AddScoped<LeaveService>();
        services.AddScoped<CorrectionService>();
        services.AddScoped<NotificationService>();
        services.AddScoped<AnnouncementService>();
        services.AddScoped<PayrollService>();
        services.AddScoped<CompanyOnboardingService>();
        services.AddScoped<PlatformService>();
        return services;
    }
}
