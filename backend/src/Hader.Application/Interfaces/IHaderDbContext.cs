using Hader.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hader.Application.Interfaces;

public interface IHaderDbContext
{
    DbSet<Company> Companies { get; }
    DbSet<CompanyRegistrationRequest> CompanyRegistrationRequests { get; }
    DbSet<User> Users { get; }
    DbSet<Device> Devices { get; }
    DbSet<WebSession> WebSessions { get; }
    DbSet<AuthChallenge> AuthChallenges { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<RecoveryCode> RecoveryCodes { get; }
    DbSet<CompanySettings> CompanySettings { get; }
    DbSet<Holiday> Holidays { get; }
    DbSet<Attendance> Attendances { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<LeaveRequest> LeaveRequests { get; }
    DbSet<LeaveBalance> LeaveBalances { get; }
    DbSet<CorrectionRequest> CorrectionRequests { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<PushToken> PushTokens { get; }
    DbSet<Announcement> Announcements { get; }
    DbSet<AnnouncementRead> AnnouncementReads { get; }
    DbSet<SalaryProfile> SalaryProfiles { get; }
    DbSet<PayrollRule> PayrollRules { get; }
    DbSet<PayrollRun> PayrollRuns { get; }
    DbSet<PayrollItem> PayrollItems { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically marks an unused, unexpired challenge as used to prevent double-spend / race conditions.
    /// Returns true if exactly one row was updated.
    /// </summary>
    Task<bool> TryConsumeChallengeAsync(Guid challengeId, Guid userId, Guid deviceId, DateTime utcNow, CancellationToken cancellationToken = default);

    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
}
