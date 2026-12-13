using Hader.Application.Interfaces;
using Hader.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hader.Infrastructure.Persistence;

public sealed class HaderDbContext : DbContext, IHaderDbContext
{
    public HaderDbContext(DbContextOptions<HaderDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<AuthChallenge> AuthChallenges => Set<AuthChallenge>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<RecoveryCode> RecoveryCodes => Set<RecoveryCode>();
    public DbSet<CompanySettings> CompanySettings => Set<CompanySettings>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HaderDbContext).Assembly);

        var isSqlServer = Database.IsSqlServer();
        var activeDeviceFilter = isSqlServer ? "[IsActive] = 1" : "IsActive = 1";

        modelBuilder.Entity<Device>()
            .HasIndex(d => d.UserId)
            .HasDatabaseName("IX_Devices_UserId_Active")
            .IsUnique()
            .HasFilter(activeDeviceFilter);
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
}
