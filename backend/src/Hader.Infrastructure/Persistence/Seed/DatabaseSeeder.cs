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
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        HaderDbContext db,
        IPasswordService passwords,
        IDateTimeProvider clock,
        IOptions<SeedAdminOptions> seedOptions,
        ILogger<DatabaseSeeder> logger)
    {
        _db = db;
        _passwords = passwords;
        _clock = clock;
        _seedOptions = seedOptions.Value;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        var now = _clock.UtcNow;

        if (!await _db.CompanySettings.AnyAsync(s => s.Id == 1, ct))
        {
            _db.CompanySettings.Add(new CompanySettings
            {
                Id = 1,
                CompanyName = "Hader",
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
            _logger.LogInformation("Seeded default CompanySettings.");
        }

        if (!await _db.PayrollRules.AnyAsync(r => r.Id == 1, ct))
        {
            _db.PayrollRules.Add(new PayrollRule
            {
                Id = 1,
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
            _logger.LogInformation("Seeded default PayrollRules.");
        }

        var adminExists = await _db.Users.AnyAsync(u => u.Role == UserRole.Admin, ct);
        if (!adminExists)
        {
            if (string.IsNullOrWhiteSpace(_seedOptions.TemporaryPassword))
            {
                _logger.LogWarning("No Admin user exists and SeedAdmin:TemporaryPassword is not configured. Skipping initial Admin seeding.");
                return;
            }

            var admin = new User
            {
                Id = Guid.NewGuid(),
                FullName = string.IsNullOrWhiteSpace(_seedOptions.FullName) ? "System Administrator" : _seedOptions.FullName.Trim(),
                Email = _seedOptions.Email.Trim().ToLowerInvariant(),
                Role = UserRole.Admin,
                JobTitle = "Administrator",
                IsActive = true,
                MustChangePassword = true,
                CreatedAtUtc = now
            };
            admin.PasswordHash = _passwords.HashPassword(admin, _seedOptions.TemporaryPassword);

            _db.Users.Add(admin);
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Seeded initial Admin account ({Email}).", admin.Email);
        }
    }
}
