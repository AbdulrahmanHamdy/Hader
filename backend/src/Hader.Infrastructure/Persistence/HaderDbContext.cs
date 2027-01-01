using Hader.Application.Interfaces;
using Hader.Application.Services;
using Hader.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Hader.Infrastructure.Persistence;

public sealed class HaderDbContext : DbContext, IHaderDbContext
{
    private sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter()
            : base(
                v => AttendanceTimeCalculator.EnsureUtc(v),
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
        {
        }
    }

    private sealed class NullableUtcDateTimeConverter : ValueConverter<DateTime?, DateTime?>
    {
        public NullableUtcDateTimeConverter()
            : base(
                v => v.HasValue ? AttendanceTimeCalculator.EnsureUtc(v.Value) : v,
                v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v)
        {
        }
    }

    public HaderDbContext(DbContextOptions<HaderDbContext> options) : base(options)
    {
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQL Server datetime2 drops DateTimeKind, causing System.Text.Json to omit the 'Z' suffix on read.
        // Force DateTimeKind.Utc for every persisted DateTime/DateTime? without altering column schemas.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanyRegistrationRequest> CompanyRegistrationRequests => Set<CompanyRegistrationRequest>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<WebSession> WebSessions => Set<WebSession>();
    public DbSet<AuthChallenge> AuthChallenges => Set<AuthChallenge>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<RecoveryCode> RecoveryCodes => Set<RecoveryCode>();
    public DbSet<CompanySettings> CompanySettings => Set<CompanySettings>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
    public DbSet<CorrectionRequest> CorrectionRequests => Set<CorrectionRequest>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<PushToken> PushTokens => Set<PushToken>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<AnnouncementRead> AnnouncementReads => Set<AnnouncementRead>();
    public DbSet<SalaryProfile> SalaryProfiles => Set<SalaryProfile>();
    public DbSet<PayrollRule> PayrollRules => Set<PayrollRule>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<PayrollItem> PayrollItems => Set<PayrollItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HaderDbContext).Assembly);

        var isSqlServer = Database.IsSqlServer();
        var activeDeviceFilter = isSqlServer ? "[IsActive] = 1" : "IsActive = 1";
        var pendingCorrectionFilter = isSqlServer ? "[Status] = 'Pending'" : "Status = 'Pending'";

        modelBuilder.Entity<Device>()
            .HasIndex(d => d.UserId)
            .HasDatabaseName("IX_Devices_UserId_Active")
            .IsUnique()
            .HasFilter(activeDeviceFilter);

        modelBuilder.Entity<CorrectionRequest>()
            .HasIndex(c => new { c.UserId, c.WorkDate })
            .HasDatabaseName("IX_CorrectionRequests_UserId_WorkDate_Pending")
            .IsUnique()
            .HasFilter(pendingCorrectionFilter);
    }

    public async Task<bool> TryConsumeChallengeAsync(
        Guid challengeId,
        Guid userId,
        Guid deviceId,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        var affected = await AuthChallenges
            .Where(c =>
                c.Id == challengeId &&
                c.UserId == userId &&
                c.DeviceId == deviceId &&
                c.UsedAtUtc == null &&
                c.ExpiresAtUtc > utcNow)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(c => c.UsedAtUtc, utcNow),
                cancellationToken);

        return affected == 1;
    }

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null)
        {
            await action(cancellationToken);
            return;
        }

        var strategy = Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await Database.BeginTransactionAsync(cancellationToken);
            await action(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        });
    }
}
