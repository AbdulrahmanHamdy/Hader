using Hader.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hader.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.FullName).HasMaxLength(150).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();
        builder.Property(u => u.Phone).HasMaxLength(30);
        builder.Property(u => u.PasswordHash).HasMaxLength(512).IsRequired();
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(u => u.JobTitle).HasMaxLength(100);
    }
}

public sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("Devices");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.PublicKey).HasMaxLength(512).IsRequired();
        builder.Property(d => d.KeyAlgorithm).HasMaxLength(40).IsRequired();
        builder.Property(d => d.Platform).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(d => d.Model).HasMaxLength(100).IsRequired();

        builder.HasOne(d => d.User)
            .WithMany(u => u.Devices)
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AuthChallengeConfiguration : IEntityTypeConfiguration<AuthChallenge>
{
    public void Configure(EntityTypeBuilder<AuthChallenge> builder)
    {
        builder.ToTable("AuthChallenges");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Nonce).HasMaxLength(128).IsRequired();
        builder.Property(c => c.Purpose).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.HasIndex(c => new { c.UserId, c.ExpiresAtUtc });

        builder.HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Device)
            .WithMany()
            .HasForeignKey(c => c.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();
        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasIndex(t => t.FamilyId);

        builder.HasOne(t => t.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Device)
            .WithMany()
            .HasForeignKey(t => t.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.ReplacedBy)
            .WithMany()
            .HasForeignKey(t => t.ReplacedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RecoveryCodeConfiguration : IEntityTypeConfiguration<RecoveryCode>
{
    public void Configure(EntityTypeBuilder<RecoveryCode> builder)
    {
        builder.ToTable("RecoveryCodes");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.CodeHash).HasMaxLength(512).IsRequired();
        builder.HasIndex(r => r.UserId);

        builder.HasOne(r => r.User)
            .WithMany(u => u.RecoveryCodes)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CompanySettingsConfiguration : IEntityTypeConfiguration<CompanySettings>
{
    public void Configure(EntityTypeBuilder<CompanySettings> builder)
    {
        builder.ToTable("CompanySettings", t => t.HasCheckConstraint("CK_CompanySettings_SingleRow", "Id = 1"));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.CompanyName).HasMaxLength(150).IsRequired();
        builder.Property(s => s.OfficeLatitude).HasPrecision(9, 6);
        builder.Property(s => s.OfficeLongitude).HasPrecision(9, 6);
        builder.Property(s => s.WeekendDays).HasMaxLength(30).IsRequired();
        builder.Property(s => s.TimeZoneId).HasMaxLength(64).IsRequired();
    }
}

public sealed class HolidayConfiguration : IEntityTypeConfiguration<Holiday>
{
    public void Configure(EntityTypeBuilder<Holiday> builder)
    {
        builder.ToTable("Holidays");
        builder.HasKey(h => h.Id);
        builder.HasIndex(h => h.Date).IsUnique();
        builder.Property(h => h.Name).HasMaxLength(150).IsRequired();
    }
}

public sealed class AttendanceConfiguration : IEntityTypeConfiguration<Attendance>
{
    public void Configure(EntityTypeBuilder<Attendance> builder)
    {
        builder.ToTable("Attendance");
        builder.HasKey(a => a.Id);
        builder.HasIndex(a => new { a.UserId, a.WorkDate }).IsUnique();

        builder.Property(a => a.CheckInLatitude).HasPrecision(9, 6);
        builder.Property(a => a.CheckInLongitude).HasPrecision(9, 6);
        builder.Property(a => a.CheckOutLatitude).HasPrecision(9, 6);
        builder.Property(a => a.CheckOutLongitude).HasPrecision(9, 6);
        builder.Property(a => a.ManualEditReason).HasMaxLength(500);

        builder.HasOne(a => a.User)
            .WithMany(u => u.Attendances)
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.LastEditedBy)
            .WithMany()
            .HasForeignKey(a => a.LastEditedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Action).HasMaxLength(80).IsRequired();
        builder.Property(l => l.Entity).HasMaxLength(80).IsRequired();
        builder.Property(l => l.EntityId).HasMaxLength(80);
        builder.Property(l => l.IpAddress).HasMaxLength(64);
        builder.HasIndex(l => l.CreatedAtUtc);

        builder.HasOne(l => l.Actor)
            .WithMany()
            .HasForeignKey(l => l.ActorId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.ToTable("LeaveRequests");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(r => r.DeductedDays).HasPrecision(6, 2);
        builder.Property(r => r.Reason).HasMaxLength(500).IsRequired();
        builder.Property(r => r.AttachmentPath).HasMaxLength(300);
        builder.Property(r => r.AttachmentFileName).HasMaxLength(200);
        builder.Property(r => r.AttachmentContentType).HasMaxLength(100);
        builder.Property(r => r.RejectionReason).HasMaxLength(500);
        builder.Property(r => r.Version).IsConcurrencyToken();

        builder.HasIndex(r => new { r.UserId, r.Status, r.StartDate, r.EndDate });
        builder.HasIndex(r => new { r.Status, r.CreatedAtUtc });

        builder.HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.ReviewedBy)
            .WithMany()
            .HasForeignKey(r => r.ReviewedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.CancelledBy)
            .WithMany()
            .HasForeignKey(r => r.CancelledById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LeaveBalanceConfiguration : IEntityTypeConfiguration<LeaveBalance>
{
    public void Configure(EntityTypeBuilder<LeaveBalance> builder)
    {
        builder.ToTable("LeaveBalances");
        builder.HasKey(b => b.Id);
        builder.HasIndex(b => new { b.UserId, b.Year }).IsUnique();
        builder.Property(b => b.AnnualTotalDays).HasPrecision(6, 2);
        builder.Property(b => b.AnnualUsedDays).HasPrecision(6, 2);
        builder.Property(b => b.SickTotalDays).HasPrecision(6, 2);
        builder.Property(b => b.SickUsedDays).HasPrecision(6, 2);
        builder.Property(b => b.Version).IsConcurrencyToken();

        builder.HasOne(b => b.User)
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CorrectionRequestConfiguration : IEntityTypeConfiguration<CorrectionRequest>
{
    public void Configure(EntityTypeBuilder<CorrectionRequest> builder)
    {
        builder.ToTable("CorrectionRequests");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(c => c.Reason).HasMaxLength(500).IsRequired();
        builder.Property(c => c.RejectionReason).HasMaxLength(500);
        builder.Property(c => c.Version).IsConcurrencyToken();
        builder.HasIndex(c => new { c.Status, c.CreatedAtUtc });

        builder.HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Attendance)
            .WithMany()
            .HasForeignKey(c => c.AttendanceId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(c => c.ReviewedBy)
            .WithMany()
            .HasForeignKey(c => c.ReviewedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Type).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(n => n.Title).HasMaxLength(160).IsRequired();
        builder.Property(n => n.Body).HasMaxLength(500).IsRequired();
        builder.Property(n => n.ReferenceType).HasMaxLength(40);
        builder.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAtUtc });

        builder.HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PushTokenConfiguration : IEntityTypeConfiguration<PushToken>
{
    public void Configure(EntityTypeBuilder<PushToken> builder)
    {
        builder.ToTable("PushTokens");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Token).HasMaxLength(512).IsRequired();
        builder.Property(t => t.Platform).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasIndex(t => new { t.UserId, t.DeviceId }).IsUnique();
        builder.HasIndex(t => t.Token);

        builder.HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Device)
            .WithMany()
            .HasForeignKey(t => t.DeviceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class AnnouncementConfiguration : IEntityTypeConfiguration<Announcement>
{
    public void Configure(EntityTypeBuilder<Announcement> builder)
    {
        builder.ToTable("Announcements");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Title).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Body).HasMaxLength(4000).IsRequired();
        builder.Property(a => a.AttachmentPath).HasMaxLength(300);
        builder.Property(a => a.AttachmentFileName).HasMaxLength(200);
        builder.Property(a => a.AttachmentContentType).HasMaxLength(100);

        builder.HasIndex(a => new { a.IsPinned, a.CreatedAtUtc });
        builder.HasIndex(a => a.ExpiresAtUtc);

        builder.HasOne(a => a.CreatedBy)
            .WithMany()
            .HasForeignKey(a => a.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AnnouncementReadConfiguration : IEntityTypeConfiguration<AnnouncementRead>
{
    public void Configure(EntityTypeBuilder<AnnouncementRead> builder)
    {
        builder.ToTable("AnnouncementReads");
        builder.HasKey(r => r.Id);
        builder.HasIndex(r => new { r.AnnouncementId, r.UserId }).IsUnique();

        builder.HasOne(r => r.Announcement)
            .WithMany(a => a.Reads)
            .HasForeignKey(r => r.AnnouncementId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class SalaryProfileConfiguration : IEntityTypeConfiguration<SalaryProfile>
{
    public void Configure(EntityTypeBuilder<SalaryProfile> builder)
    {
        builder.ToTable("SalaryProfiles");
        builder.HasKey(s => s.Id);
        builder.HasIndex(s => s.UserId).IsUnique();
        builder.Property(s => s.BaseSalary).HasPrecision(18, 2);
        builder.Property(s => s.Currency).HasMaxLength(10).IsRequired();
        builder.Property(s => s.Version).IsConcurrencyToken();

        builder.HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PayrollRuleConfiguration : IEntityTypeConfiguration<PayrollRule>
{
    public void Configure(EntityTypeBuilder<PayrollRule> builder)
    {
        builder.ToTable("PayrollRules", t => t.HasCheckConstraint("CK_PayrollRules_SingleRow", "[Id] = 1"));
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.DailyDivisor).HasPrecision(9, 4);
        builder.Property(r => r.StandardDailyHours).HasPrecision(9, 2);
        builder.Property(r => r.LateDeductionMode).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(r => r.LateDeductionValue).HasPrecision(18, 4);
        builder.Property(r => r.AbsenceDeductionFactor).HasPrecision(9, 4);
        builder.Property(r => r.UnpaidLeaveDeductionFactor).HasPrecision(9, 4);
        builder.Property(r => r.OvertimeRateMultiplier).HasPrecision(9, 4);
    }
}

public sealed class PayrollRunConfiguration : IEntityTypeConfiguration<PayrollRun>
{
    public void Configure(EntityTypeBuilder<PayrollRun> builder)
    {
        builder.ToTable("PayrollRuns");
        builder.HasKey(r => r.Id);
        builder.HasIndex(r => new { r.Year, r.Month }).IsUnique();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(r => r.RulesSnapshotJson).IsRequired();
        builder.Property(r => r.Version).IsConcurrencyToken();

        builder.HasOne(r => r.GeneratedBy)
            .WithMany()
            .HasForeignKey(r => r.GeneratedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.LockedBy)
            .WithMany()
            .HasForeignKey(r => r.LockedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PayrollItemConfiguration : IEntityTypeConfiguration<PayrollItem>
{
    public void Configure(EntityTypeBuilder<PayrollItem> builder)
    {
        builder.ToTable("PayrollItems");
        builder.HasKey(i => i.Id);
        builder.HasIndex(i => new { i.PayrollRunId, i.UserId }).IsUnique();
        builder.Property(i => i.CurrencySnapshot).HasMaxLength(10).IsRequired();
        builder.Property(i => i.BaseSalarySnapshot).HasPrecision(18, 2);
        builder.Property(i => i.ApprovedPaidLeaveDays).HasPrecision(6, 2);
        builder.Property(i => i.UnpaidLeaveDays).HasPrecision(6, 2);
        builder.Property(i => i.LateDeduction).HasPrecision(18, 2);
        builder.Property(i => i.AbsenceDeduction).HasPrecision(18, 2);
        builder.Property(i => i.UnpaidLeaveDeduction).HasPrecision(18, 2);
        builder.Property(i => i.OvertimeAmount).HasPrecision(18, 2);
        builder.Property(i => i.ManualBonus).HasPrecision(18, 2);
        builder.Property(i => i.ManualDeduction).HasPrecision(18, 2);
        builder.Property(i => i.ManualAdjustmentReason).HasMaxLength(500);
        builder.Property(i => i.NetSalary).HasPrecision(18, 2);
        builder.Property(i => i.Version).IsConcurrencyToken();

        builder.HasOne(i => i.PayrollRun)
            .WithMany(r => r.Items)
            .HasForeignKey(i => i.PayrollRunId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.User)
            .WithMany()
            .HasForeignKey(i => i.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
