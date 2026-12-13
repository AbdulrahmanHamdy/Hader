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
        return services;
    }
}
