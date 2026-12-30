using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Common;
using Hader.Domain.Entities;
using Hader.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hader.Application.Services;

public sealed class NotificationService
{
    private readonly IHaderDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IPushNotificationSender _pushSender;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        IHaderDbContext db,
        ITenantContext tenant,
        IDateTimeProvider clock,
        IPushNotificationSender pushSender,
        ILogger<NotificationService> logger)
    {
        _db = db;
        _tenant = tenant;
        _clock = clock;
        _pushSender = pushSender;
        _logger = logger;
    }

    public async Task NotifyAdminsAsync(
        Guid companyId,
        NotificationType type,
        string title,
        string body,
        string? referenceType,
        Guid? referenceId,
        CancellationToken ct = default)
    {
        var adminIds = await _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId && u.IsActive && u.Role == UserRole.Admin)
            .Select(u => u.Id)
            .ToListAsync(ct);

        if (adminIds.Count == 0)
        {
            return;
        }

        await NotifyUsersInternalAsync(companyId, adminIds, type, title, body, referenceType, referenceId, ct);
    }

    public async Task NotifyUserAsync(
        Guid? companyId,
        Guid userId,
        NotificationType type,
        string title,
        string body,
        string? referenceType,
        Guid? referenceId,
        CancellationToken ct = default)
    {
        await NotifyUsersInternalAsync(companyId, [userId], type, title, body, referenceType, referenceId, ct);
    }

    public async Task NotifyAllActiveEmployeesAsync(
        Guid companyId,
        NotificationType type,
        string title,
        string body,
        string? referenceType,
        Guid? referenceId,
        CancellationToken ct = default)
    {
        var employeeIds = await _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId && u.IsActive && u.Role == UserRole.Employee)
            .Select(u => u.Id)
            .ToListAsync(ct);

        if (employeeIds.Count == 0)
        {
            return;
        }

        await NotifyUsersInternalAsync(companyId, employeeIds, type, title, body, referenceType, referenceId, ct);
    }

    public async Task<NotificationsPageDto> GetMyNotificationsAsync(
        Guid userId,
        bool? unreadOnly,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);

        var unreadCount = await _db.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead, ct);

        var query = _db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        if (unreadOnly == true)
        {
            query = query.Where(n => !n.IsRead);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(n => n.CreatedAtUtc)
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .ToListAsync(ct);

        var totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)normSize);
        return new NotificationsPageDto(
            items.Select(MapDto).ToList(),
            normPage,
            normSize,
            total,
            totalPages,
            unreadCount);
    }

    public async Task<NotificationDto> MarkReadAsync(Guid userId, Guid notificationId, CancellationToken ct)
    {
        var entity = await _db.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId, ct)
            ?? throw AppException.NotFound("Notification not found.");

        if (!entity.IsRead)
        {
            entity.IsRead = true;
            entity.ReadAtUtc = _clock.UtcNow;
            await _db.SaveChangesAsync(ct);
        }

        return MapDto(entity);
    }

    public async Task<int> MarkAllReadAsync(Guid userId, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var unread = await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(ct);

        if (unread.Count == 0)
        {
            return 0;
        }

        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAtUtc = now;
        }

        await _db.SaveChangesAsync(ct);
        return unread.Count;
    }

    public async Task RegisterPushTokenAsync(
        Guid userId,
        Guid deviceId,
        RegisterPushTokenRequest request,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var activeDeviceExists = await _db.Devices
            .AsNoTracking()
            .AnyAsync(d => d.CompanyId == companyId && d.Id == deviceId && d.UserId == userId && d.IsActive, ct);

        if (!activeDeviceExists)
        {
            throw AppException.Unauthorized(ErrorCodes.DeviceRevoked, "Active registered device not found.");
        }

        var now = _clock.UtcNow;
        var trimmedToken = request.Token.Trim();

        var staleDuplicates = await _db.PushTokens
            .Where(t => t.Token == trimmedToken && t.DeviceId != deviceId)
            .ToListAsync(ct);
        if (staleDuplicates.Count > 0)
        {
            _db.PushTokens.RemoveRange(staleDuplicates);
        }

        var existing = await _db.PushTokens
            .FirstOrDefaultAsync(t => t.CompanyId == companyId && t.UserId == userId && t.DeviceId == deviceId, ct);

        if (existing is null)
        {
            _db.PushTokens.Add(new PushToken
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = userId,
                DeviceId = deviceId,
                Token = trimmedToken,
                Platform = request.Platform,
                UpdatedAtUtc = now
            });
        }
        else
        {
            existing.Token = trimmedToken;
            existing.Platform = request.Platform;
            existing.UpdatedAtUtc = now;
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task<ReminderScheduleDto> GetReminderScheduleAsync(Guid userId, CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var settings = await _db.CompanySettings.AsNoTracking().FirstOrDefaultAsync(s => s.CompanyId == companyId, ct)
            ?? throw AppException.NotFound("Company settings have not been initialized.");

        var today = AttendanceTimeCalculator.GetWorkDate(_clock.UtcNow, settings.TimeZoneId);
        var windowEnd = today.AddDays(30);

        var holidayDates = await _db.Holidays
            .AsNoTracking()
            .Where(h => h.CompanyId == companyId && h.Date >= today && h.Date <= windowEnd)
            .OrderBy(h => h.Date)
            .Select(h => h.Date)
            .Distinct()
            .ToListAsync(ct);

        var approvedLeaves = await _db.LeaveRequests
            .AsNoTracking()
            .Where(r =>
                r.CompanyId == companyId &&
                r.UserId == userId &&
                r.Status == RequestStatus.Approved &&
                (r.Type == LeaveType.AnnualLeave || r.Type == LeaveType.SickLeave || r.Type == LeaveType.UnpaidLeave) &&
                r.EndDate >= today &&
                r.StartDate <= windowEnd)
            .Select(r => new { r.StartDate, r.EndDate })
            .ToListAsync(ct);

        var leaveDates = new SortedSet<DateOnly>();
        foreach (var leave in approvedLeaves)
        {
            var start = leave.StartDate < today ? today : leave.StartDate;
            var end = leave.EndDate > windowEnd ? windowEnd : leave.EndDate;
            for (var d = start; d <= end; d = d.AddDays(1))
            {
                leaveDates.Add(d);
            }
        }

        return new ReminderScheduleDto(
            settings.TimeZoneId,
            settings.WorkStartTime,
            settings.WorkEndTime,
            settings.GetWeekendDaySet().Select(d => (int)d).OrderBy(x => x).ToList(),
            holidayDates,
            leaveDates.ToList());
    }

    private async Task NotifyUsersInternalAsync(
        Guid? companyId,
        IReadOnlyCollection<Guid> userIds,
        NotificationType type,
        string title,
        string body,
        string? referenceType,
        Guid? referenceId,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var distinctUsers = userIds.Distinct().ToList();
        var notifications = distinctUsers.Select(uid => new Notification
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            UserId = uid,
            Type = type,
            Title = title,
            Body = body,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            IsRead = false,
            CreatedAtUtc = now
        }).ToList();

        _db.Notifications.AddRange(notifications);
        await _db.SaveChangesAsync(ct);

        await DispatchPushBestEffortAsync(distinctUsers, type, title, body, referenceType, referenceId, ct);
    }

    private async Task DispatchPushBestEffortAsync(
        IReadOnlyCollection<Guid> userIds,
        NotificationType type,
        string title,
        string body,
        string? referenceType,
        Guid? referenceId,
        CancellationToken ct)
    {
        try
        {
            var tokens = await _db.PushTokens
                .Where(t => userIds.Contains(t.UserId) && t.Device.IsActive && t.User.IsActive)
                .ToListAsync(ct);

            if (tokens.Count == 0)
            {
                return;
            }

            var data = new Dictionary<string, string>
            {
                ["type"] = type.ToString()
            };
            if (!string.IsNullOrWhiteSpace(referenceType))
            {
                data["referenceType"] = referenceType;
            }
            if (referenceId.HasValue)
            {
                data["referenceId"] = referenceId.Value.ToString();
            }

            var invalidTokens = new List<PushToken>();
            foreach (var pushToken in tokens)
            {
                try
                {
                    var result = await _pushSender.SendAsync(pushToken.Token, title, body, data, ct);
                    if (result.IsUnregistered)
                    {
                        invalidTokens.Add(pushToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Best-effort FCM send failed for device {DeviceId}.", pushToken.DeviceId);
                }
            }

            if (invalidTokens.Count > 0)
            {
                _db.PushTokens.RemoveRange(invalidTokens);
                await _db.SaveChangesAsync(ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Best-effort push dispatch failed for notification type {NotificationType}.", type);
        }
    }

    private static NotificationDto MapDto(Notification n)
    {
        return new NotificationDto(
            n.Id,
            n.Type,
            n.Title,
            n.Body,
            n.ReferenceType,
            n.ReferenceId,
            n.IsRead,
            n.ReadAtUtc,
            n.CreatedAtUtc);
    }
}
