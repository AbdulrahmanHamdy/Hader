using Hader.Application.Common;
using Hader.Application.Interfaces;
using Hader.Domain.Entities;
using Hader.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hader.Infrastructure.Persistence.Seed;

public sealed class DatabaseSeeder
{
    private readonly HaderDbContext _db;
    private readonly IPasswordService _passwords;
    private readonly IDateTimeProvider _clock;
    private readonly SeedAdminOptions _seedOptions;
    private readonly SeedPlatformAdminOptions _platformOptions;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        HaderDbContext db,
        IPasswordService passwords,
        IDateTimeProvider clock,
        IOptions<SeedAdminOptions> seedOptions,
        IOptions<SeedPlatformAdminOptions> platformOptions,
        ILogger<DatabaseSeeder> logger)
    {
        _db = db;
        _passwords = passwords;
        _clock = clock;
        _seedOptions = seedOptions.Value;
        _platformOptions = platformOptions.Value;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        var now = _clock.UtcNow;

        // 1. Seed Platform Super Admin if configured and absent (never assigned to any company)
        var superAdminExists = await _db.Users.AnyAsync(u => u.Role == UserRole.PlatformSuperAdmin, ct);
        if (!superAdminExists)
        {
            if (string.IsNullOrWhiteSpace(_platformOptions.TemporaryPassword))
            {
                _logger.LogWarning("No PlatformSuperAdmin exists and SeedPlatformAdmin:TemporaryPassword is not configured.");
            }
            else
            {
                var superAdmin = new User
                {
                    Id = Guid.NewGuid(),
                    CompanyId = null,
                    FullName = string.IsNullOrWhiteSpace(_platformOptions.FullName)
                        ? "Platform Super Admin"
                        : _platformOptions.FullName.Trim(),
                    Email = _platformOptions.Email.Trim().ToLowerInvariant(),
                    Role = UserRole.PlatformSuperAdmin,
                    JobTitle = "Platform Owner",
                    IsActive = true,
                    MustChangePassword = true,
                    CreatedAtUtc = now
                };
                superAdmin.PasswordHash = _passwords.HashPassword(superAdmin, _platformOptions.TemporaryPassword);
                _db.Users.Add(superAdmin);
                await _db.SaveChangesAsync(ct);
                _logger.LogInformation("Seeded initial PlatformSuperAdmin account ({Email}).", superAdmin.Email);
            }
        }

        // 2. Ensure at least one initial Company exists (for fresh dev/test databases)
        var company = await _db.Companies.FirstOrDefaultAsync(ct);
        if (company is null)
        {
            var initialName = string.IsNullOrWhiteSpace(_seedOptions.CompanyName)
                ? "Hader"
                : _seedOptions.CompanyName.Trim();
            var initialEmail = string.IsNullOrWhiteSpace(_seedOptions.CompanyEmail)
                ? "contact@hader.local"
                : _seedOptions.CompanyEmail.Trim().ToLowerInvariant();

            company = new Company
            {
                Id = Guid.NewGuid(),
                Name = initialName,
                Slug = "hader-default",
                Email = initialEmail,
                Status = CompanyStatus.Active,
                ActivatedAtUtc = now,
                CreatedAtUtc = now,
                Version = 1
            };
            _db.Companies.Add(company);
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Seeded initial Company ({CompanyName}).", company.Name);
        }

        if (!await _db.CompanySettings.AnyAsync(s => s.CompanyId == company.Id, ct))
        {
            var nextSettingsId = (await _db.CompanySettings.MaxAsync(s => (int?)s.Id, ct) ?? 0) + 1;
            _db.CompanySettings.Add(new CompanySettings
            {
                Id = nextSettingsId,
                CompanyId = company.Id,
                CompanyName = company.Name,
                OfficeLatitude = 30.044420m,
                OfficeLongitude = 31.235712m,
                AllowedRadiusMeters = 100,
                MaxAccuracyMeters = 50,
                WorkStartTime = new TimeOnly(9, 0),
                WorkEndTime = new TimeOnly(17, 0),
                LateGraceMinutes = 15,
                WeekendDays = "5,6",
                TimeZoneId = "Africa/Cairo",
                UpdatedAtUtc = now
            });
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Seeded default CompanySettings for {CompanyId}.", company.Id);
        }

        if (!await _db.PayrollRules.AnyAsync(r => r.CompanyId == company.Id, ct))
        {
            var nextRuleId = (await _db.PayrollRules.MaxAsync(r => (int?)r.Id, ct) ?? 0) + 1;
            _db.PayrollRules.Add(new PayrollRule
            {
                Id = nextRuleId,
                CompanyId = company.Id,
                DailyDivisor = 30.0000m,
                StandardDailyHours = 8.00m,
                LateDeductionMode = LateDeductionMode.PerMinuteProportional,
                LateDeductionValue = 1.0000m,
                AbsenceDeductionFactor = 1.0000m,
                UnpaidLeaveDeductionFactor = 1.0000m,
                OvertimeThresholdMinutes = 30,
                OvertimeRateMultiplier = 1.5000m,
                UpdatedAtUtc = now
            });
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Seeded default PayrollRules for {CompanyId}.", company.Id);
        }

        var adminExists = await _db.Users.AnyAsync(u => u.CompanyId == company.Id && u.Role == UserRole.Admin, ct);
        if (!adminExists)
        {
            if (string.IsNullOrWhiteSpace(_seedOptions.TemporaryPassword))
            {
                _logger.LogWarning("No Company Admin exists and SeedAdmin:TemporaryPassword is not configured. Skipping initial Admin seeding.");
                return;
            }

            var admin = new User
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                FullName = string.IsNullOrWhiteSpace(_seedOptions.FullName) ? "System Administrator" : _seedOptions.FullName.Trim(),
                Email = _seedOptions.Email.Trim().ToLowerInvariant(),
                Role = UserRole.Admin,
                AdminTier = AdminTier.Primary,
                JobTitle = "Primary Administrator",
                IsActive = true,
                MustChangePassword = true,
                CreatedAtUtc = now
            };
            admin.PasswordHash = _passwords.HashPassword(admin, _seedOptions.TemporaryPassword);

            _db.Users.Add(admin);
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Seeded initial Company Admin account ({Email}).", admin.Email);
        }
    }
}
