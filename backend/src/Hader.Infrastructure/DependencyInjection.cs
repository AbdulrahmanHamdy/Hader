using Hader.Application.Interfaces;
using Hader.Infrastructure.Persistence;
using Hader.Infrastructure.Persistence.Seed;
using Hader.Infrastructure.Reports;
using Hader.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hader.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool useCustomDbOptions = false)
    {
        if (!useCustomDbOptions)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

            services.AddDbContext<HaderDbContext>(options =>
                options.UseSqlServer(connectionString, sql =>
                {
                    sql.MigrationsAssembly(typeof(HaderDbContext).Assembly.FullName);
                    sql.EnableRetryOnFailure(maxRetryCount: 3);
                }));
        }

        services.AddMemoryCache();
        services.AddScoped<IHaderDbContext>(sp => sp.GetRequiredService<HaderDbContext>());
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IPasswordService, IdentityPasswordService>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<ISignatureVerifier, EcdsaSignatureVerifier>();
        services.AddScoped<IAuditLogger, AuditLogger>();
        services.AddScoped<IRevocationCache, MemoryRevocationCache>();
        services.AddSingleton<IExcelExportService, ClosedXmlExcelExportService>();
        services.AddScoped<DatabaseSeeder>();

        return services;
    }
}
