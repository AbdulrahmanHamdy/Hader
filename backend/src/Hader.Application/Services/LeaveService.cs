using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Common;
using Hader.Domain.Entities;
using Hader.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Hader.Application.Services;

public sealed class LeaveService
{
    private readonly IHaderDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IPrivateFileStorage _files;
    private readonly IAuditLogger _audit;
    private readonly NotificationService _notifications;

    public LeaveService(
        IHaderDbContext db,
        ITenantContext tenant,
        IDateTimeProvider clock,
        IPrivateFileStorage files,
        IAuditLogger audit,
        NotificationService notifications)
    {
        _db = db;
        _tenant = tenant;
        _clock = clock;
        _files = files;
        _audit = audit;
        _notifications = notifications;
    }

    public async Task<LeaveBalanceDto> GetMyBalanceAsync(Guid userId, int? year, CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var settings = await GetSettingsAsync(companyId, ct);
        var targetYear = year ?? AttendanceTimeCalculator.GetWorkDate(_clock.UtcNow, settings.TimeZoneId).Year;

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.CompanyId == companyId && u.Id == userId, ct)
            ?? throw AppException.NotFound("User not found.");

        var balance = await _db.LeaveBalances
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.CompanyId == companyId && b.UserId == userId && b.Year == targetYear, ct);

        return MapBalance(user, targetYear, balance);
    }

    public async Task<PagedResult<LeaveRequestDto>> GetMyRequestsAsync(
        Guid userId,
        RequestStatus? status,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);
        var query = _db.LeaveRequests
            .AsNoTracking()
            .Include(r => r.User)
            .Where(r => r.CompanyId == companyId && r.UserId == userId);

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .ToListAsync(ct);

        return new PagedResult<LeaveRequestDto>(items.Select(MapRequest).ToList(), normPage, normSize, total);
    }

    public async Task<LeaveRequestDto> CreateRequestAsync(
        Guid userId,
        CreateLeaveRequestDto request,
        Stream? attachmentStream,
        string? attachmentFileName,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var settings = await GetSettingsAsync(companyId, ct);
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.CompanyId == companyId && u.Id == userId, ct)
            ?? throw AppException.NotFound("User not found.");

        await EnsureNoOverlapAsync(companyId, userId, request.Type, request.StartDate, request.EndDate, excludeId: null, ct);

        decimal deductedDays = 0;
        if (IsDateBasedLeave(request.Type))
        {
            var holidayDates = (await _db.Holidays
                .AsNoTracking()
                .Where(h => h.CompanyId == companyId && h.Date >= request.StartDate && h.Date <= request.EndDate)
                .Select(h => h.Date)
                .ToListAsync(ct))
                .ToHashSet();

            deductedDays = AttendanceTimeCalculator.CountExpectedWorkingDays(
                request.StartDate,
                request.EndDate,
                settings.GetWeekendDaySet(),
                holidayDates);

            if (deductedDays <= 0)
            {
                throw AppException.BadRequest(
                    ErrorCodes.ValidationError,
                    "The selected date range contains no working days.");
            }

            if (request.Type is LeaveType.AnnualLeave or LeaveType.SickLeave)
            {
                var balance = await _db.LeaveBalances
                    .AsNoTracking()
                    .FirstOrDefaultAsync(b => b.CompanyId == companyId && b.UserId == userId && b.Year == request.StartDate.Year, ct);

                EnsureSufficientBalance(request.Type, balance, deductedDays);
            }
        }

        StoredFileMetadata? storedFile = null;
        if (attachmentStream is not null && !string.IsNullOrWhiteSpace(attachmentFileName))
        {
            storedFile = await _files.SaveValidatedFileAsync(attachmentStream, attachmentFileName, allowPdf: true, ct);
        }

        var entity = new LeaveRequest
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            UserId = userId,
            Type = request.Type,
            Status = RequestStatus.Pending,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            PermissionMinutes = IsPermission(request.Type) ? request.PermissionMinutes : null,
            DeductedDays = deductedDays,
            Reason = request.Reason.Trim(),
            AttachmentPath = storedFile?.RelativePath,
            AttachmentFileName = storedFile?.SanitizedFileName,
            AttachmentContentType = storedFile?.ContentType,
            CreatedAtUtc = now,
            Version = 1
        };

        try
        {
            _db.LeaveRequests.Add(entity);
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            await _files.DeleteAsync(storedFile?.RelativePath, ct);
            throw;
        }

        await _audit.LogAsync(
            userId,
            "LEAVE_REQUEST_CREATED",
            "LeaveRequest",
            entity.Id.ToString(),
            null,
            new { entity.Type, entity.StartDate, entity.EndDate, entity.PermissionMinutes, entity.DeductedDays },
            ipAddress,
            ct,
            companyId);

        await _notifications.NotifyAdminsAsync(
            companyId,
            NotificationType.LeaveSubmitted,
            "New Leave Request",
            "A new leave or permission request is awaiting review.",
            "LeaveRequest",
            entity.Id,
            ct);

        entity.User = user;
        return MapRequest(entity);
    }

    public async Task<LeaveRequestDto> CancelMyRequestAsync(
        Guid userId,
        Guid requestId,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var entity = await _db.LeaveRequests
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.CompanyId == companyId && r.Id == requestId && r.UserId == userId, ct)
            ?? throw AppException.NotFound("Leave request not found.");

        if (entity.Status != RequestStatus.Pending)
        {
            throw AppException.Conflict(ErrorCodes.Conflict, "Only pending requests can be cancelled.");
        }

        entity.Status = RequestStatus.Cancelled;
        entity.CancelledById = userId;
        entity.CancelledAtUtc = _clock.UtcNow;
        entity.Version++;

        await SaveWithConcurrencyCheckAsync(ct);
        await _audit.LogAsync(userId, "LEAVE_REQUEST_CANCELLED", "LeaveRequest", entity.Id.ToString(), null, null, ipAddress, ct, companyId);

        return MapRequest(entity);
    }

    public async Task<(Stream Stream, string FileName, string ContentType)> GetAttachmentAsync(
        Guid actorId,
        bool isAdmin,
        Guid requestId,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var entity = await _db.LeaveRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.CompanyId == companyId && r.Id == requestId, ct)
            ?? throw AppException.NotFound("Leave request not found.");

        if (!isAdmin && entity.UserId != actorId)
        {
            throw AppException.Forbidden(ErrorCodes.Forbidden, "You are not allowed to access this attachment.");
        }

        if (string.IsNullOrWhiteSpace(entity.AttachmentPath) || string.IsNullOrWhiteSpace(entity.AttachmentContentType))
        {
            throw AppException.NotFound("No attachment exists for this request.");
        }

        var stream = await _files.OpenReadAsync(entity.AttachmentPath, ct)
            ?? throw AppException.NotFound("Attachment file not found.");

        return (stream, entity.AttachmentFileName ?? "attachment", entity.AttachmentContentType);
    }

    public async Task<PagedResult<LeaveRequestDto>> GetAdminRequestsAsync(
        Guid? employeeId,
        RequestStatus? status,
        LeaveType? type,
        DateOnly? from,
        DateOnly? to,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);
        var query = _db.LeaveRequests
            .AsNoTracking()
            .Include(r => r.User)
            .Where(r => r.CompanyId == companyId);

        if (employeeId.HasValue)
        {
            query = query.Where(r => r.UserId == employeeId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        if (type.HasValue)
        {
            query = query.Where(r => r.Type == type.Value);
        }

        if (from.HasValue)
        {
            query = query.Where(r => r.EndDate >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(r => r.StartDate <= to.Value);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(r => r.Status == RequestStatus.Pending ? 0 : 1)
            .ThenByDescending(r => r.CreatedAtUtc)
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .ToListAsync(ct);

        return new PagedResult<LeaveRequestDto>(items.Select(MapRequest).ToList(), normPage, normSize, total);
    }

    public async Task<LeaveRequestDto> ApproveAsync(
        Guid adminId,
        Guid requestId,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var entity = await _db.LeaveRequests
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.CompanyId == companyId && r.Id == requestId, ct)
            ?? throw AppException.NotFound("Leave request not found.");

        if (entity.Status != RequestStatus.Pending)
        {
            throw AppException.Conflict(ErrorCodes.ConcurrencyConflict, "This leave request has already been processed.");
        }

        await EnsureNoOverlapAsync(companyId, entity.UserId, entity.Type, entity.StartDate, entity.EndDate, excludeId: entity.Id, ct);

        if (entity.Type is LeaveType.AnnualLeave or LeaveType.SickLeave)
        {
            var balance = await _db.LeaveBalances
                .FirstOrDefaultAsync(b => b.CompanyId == companyId && b.UserId == entity.UserId && b.Year == entity.StartDate.Year, ct);

            EnsureSufficientBalance(entity.Type, balance, entity.DeductedDays);

            if (entity.Type == LeaveType.AnnualLeave)
            {
                balance!.AnnualUsedDays += entity.DeductedDays;
            }
            else
            {
                balance!.SickUsedDays += entity.DeductedDays;
            }

            balance.UpdatedAtUtc = now;
            balance.Version++;
        }

        entity.Status = RequestStatus.Approved;
        entity.ReviewedById = adminId;
        entity.ReviewedAtUtc = now;
        entity.Version++;

        await SaveWithConcurrencyCheckAsync(ct);

        if (entity.Type == LeaveType.LateArrivalPermission)
        {
            await RecalculateAttendanceLateMinutesAsync(companyId, entity.UserId, entity.StartDate, ct);
        }

        await _audit.LogAsync(
            adminId,
            "LEAVE_REQUEST_APPROVED",
            "LeaveRequest",
            entity.Id.ToString(),
            new { Status = RequestStatus.Pending },
            new { Status = RequestStatus.Approved, entity.DeductedDays },
            ipAddress,
            ct,
            companyId);

        await _notifications.NotifyUserAsync(
            companyId,
            entity.UserId,
            NotificationType.LeaveReviewed,
            "Leave Request Approved",
            "Your leave request has been approved.",
            "LeaveRequest",
            entity.Id,
            ct);

        return MapRequest(entity);
    }

    public async Task<LeaveRequestDto> RejectAsync(
        Guid adminId,
        Guid requestId,
        string reason,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var entity = await _db.LeaveRequests
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.CompanyId == companyId && r.Id == requestId, ct)
            ?? throw AppException.NotFound("Leave request not found.");

        if (entity.Status != RequestStatus.Pending)
        {
            throw AppException.Conflict(ErrorCodes.ConcurrencyConflict, "This leave request has already been processed.");
        }

        entity.Status = RequestStatus.Rejected;
        entity.ReviewedById = adminId;
        entity.ReviewedAtUtc = now;
        entity.RejectionReason = reason.Trim();
        entity.Version++;

        await SaveWithConcurrencyCheckAsync(ct);

        await _audit.LogAsync(
            adminId,
            "LEAVE_REQUEST_REJECTED",
            "LeaveRequest",
            entity.Id.ToString(),
            new { Status = RequestStatus.Pending },
            new { Status = RequestStatus.Rejected, entity.RejectionReason },
            ipAddress,
            ct,
            companyId);

        await _notifications.NotifyUserAsync(
            companyId,
            entity.UserId,
            NotificationType.LeaveReviewed,
            "Leave Request Updated",
            "Your leave request has been reviewed.",
            "LeaveRequest",
            entity.Id,
            ct);

        return MapRequest(entity);
    }

    public async Task<LeaveRequestDto> CancelApprovedAsync(
        Guid adminId,
        Guid requestId,
        string? reason,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var entity = await _db.LeaveRequests
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.CompanyId == companyId && r.Id == requestId, ct)
            ?? throw AppException.NotFound("Leave request not found.");

        if (entity.Status != RequestStatus.Approved)
        {
            throw AppException.Conflict(ErrorCodes.Conflict, "Only approved leave requests can be cancelled by an admin.");
        }

        if (entity.Type is LeaveType.AnnualLeave or LeaveType.SickLeave)
        {
            var balance = await _db.LeaveBalances
                .FirstOrDefaultAsync(b => b.CompanyId == companyId && b.UserId == entity.UserId && b.Year == entity.StartDate.Year, ct);

            if (balance is not null)
            {
                if (entity.Type == LeaveType.AnnualLeave)
                {
                    balance.AnnualUsedDays = Math.Max(0m, balance.AnnualUsedDays - entity.DeductedDays);
                }
                else
                {
                    balance.SickUsedDays = Math.Max(0m, balance.SickUsedDays - entity.DeductedDays);
                }

                balance.UpdatedAtUtc = now;
                balance.Version++;
            }
        }

        entity.Status = RequestStatus.Cancelled;
        entity.CancelledById = adminId;
        entity.CancelledAtUtc = now;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            entity.RejectionReason = reason.Trim();
        }
        entity.Version++;

        await SaveWithConcurrencyCheckAsync(ct);

        if (entity.Type == LeaveType.LateArrivalPermission)
        {
            await RecalculateAttendanceLateMinutesAsync(companyId, entity.UserId, entity.StartDate, ct);
        }

        await _audit.LogAsync(
            adminId,
            "LEAVE_APPROVED_CANCELLED",
            "LeaveRequest",
            entity.Id.ToString(),
            new { Status = RequestStatus.Approved },
            new { Status = RequestStatus.Cancelled, RestoredDays = entity.DeductedDays, Reason = reason },
            ipAddress,
            ct,
            companyId);

        return MapRequest(entity);
    }

    public async Task<PagedResult<LeaveBalanceDto>> GetAdminBalancesAsync(
        int? year,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var settings = await GetSettingsAsync(companyId, ct);
        var targetYear = year ?? AttendanceTimeCalculator.GetWorkDate(_clock.UtcNow, settings.TimeZoneId).Year;
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);

        var query = _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId && u.Role == UserRole.Employee)
            .OrderBy(u => u.FullName);

        var total = await query.CountAsync(ct);
        var employees = await query
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .ToListAsync(ct);

        var empIds = employees.Select(e => e.Id).ToList();
        var balances = await _db.LeaveBalances
            .AsNoTracking()
            .Where(b => b.CompanyId == companyId && b.Year == targetYear && empIds.Contains(b.UserId))
            .ToDictionaryAsync(b => b.UserId, ct);

        var items = employees.Select(e =>
        {
            balances.TryGetValue(e.Id, out var bal);
            return MapBalance(e, targetYear, bal);
        }).ToList();

        return new PagedResult<LeaveBalanceDto>(items, normPage, normSize, total);
    }

    public async Task<LeaveBalanceDto> SetBalanceAsync(
        Guid adminId,
        Guid userId,
        int year,
        SetLeaveBalanceRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        if (year < 2020 || year > 2100)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "Invalid year.");
        }

        var companyId = _tenant.RequireCompanyId();
        var user = await _db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.CompanyId == companyId && u.Role == UserRole.Employee && u.Id == userId, ct)
            ?? throw AppException.NotFound("Employee not found.");

        var now = _clock.UtcNow;
        var balance = await _db.LeaveBalances
            .FirstOrDefaultAsync(b => b.CompanyId == companyId && b.UserId == userId && b.Year == year, ct);

        object? oldVal = null;
        if (balance is null)
        {
            balance = new LeaveBalance
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = userId,
                Year = year,
                AnnualTotalDays = request.AnnualTotalDays,
                SickTotalDays = request.SickTotalDays,
                UpdatedAtUtc = now,
                Version = 1
            };
            _db.LeaveBalances.Add(balance);
        }
        else
        {
            if (request.AnnualTotalDays < balance.AnnualUsedDays ||
                request.SickTotalDays < balance.SickUsedDays)
            {
                throw AppException.BadRequest(
                    ErrorCodes.ValidationError,
                    "Total leave days cannot be less than already used days.");
            }

            oldVal = new { balance.AnnualTotalDays, balance.SickTotalDays };
            balance.AnnualTotalDays = request.AnnualTotalDays;
            balance.SickTotalDays = request.SickTotalDays;
            balance.UpdatedAtUtc = now;
            balance.Version++;
        }

        await SaveWithConcurrencyCheckAsync(ct);

        await _audit.LogAsync(
            adminId,
            "LEAVE_BALANCE_UPDATED",
            "LeaveBalance",
            balance.Id.ToString(),
            oldVal,
            new { userId, year, balance.AnnualTotalDays, balance.SickTotalDays },
            ipAddress,
            ct,
            companyId);

        return MapBalance(user, year, balance);
    }

    private async Task EnsureNoOverlapAsync(
        Guid companyId,
        Guid userId,
        LeaveType newType,
        DateOnly startDate,
        DateOnly endDate,
        Guid? excludeId,
        CancellationToken ct)
    {
        var activeStatuses = new[] { RequestStatus.Pending, RequestStatus.Approved };
        var overlapping = await _db.LeaveRequests
            .AsNoTracking()
            .Where(r =>
                r.CompanyId == companyId &&
                r.UserId == userId &&
                (excludeId == null || r.Id != excludeId.Value) &&
                activeStatuses.Contains(r.Status) &&
                r.StartDate <= endDate &&
                r.EndDate >= startDate)
            .ToListAsync(ct);

        if (overlapping.Count == 0)
        {
            return;
        }

        if (IsDateBasedLeave(newType))
        {
            throw AppException.Conflict(
                ErrorCodes.OverlappingLeaveRequest,
                "This leave overlaps an existing pending or approved request.");
        }

        // Permission on a single day: conflicts with any full-day leave OR same permission type
        var hasConflict = overlapping.Any(r => IsDateBasedLeave(r.Type) || r.Type == newType);
        if (hasConflict)
        {
            throw AppException.Conflict(
                ErrorCodes.OverlappingLeaveRequest,
                "This permission overlaps an existing leave or permission request.");
        }
    }

    private async Task RecalculateAttendanceLateMinutesAsync(Guid companyId, Guid userId, DateOnly workDate, CancellationToken ct)
    {
        var attendance = await _db.Attendances
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.UserId == userId && a.WorkDate == workDate, ct);
        if (attendance is null || !attendance.CheckInUtc.HasValue)
        {
            return;
        }

        var settings = await GetSettingsAsync(companyId, ct);
        var approvedPermMinutes = await _db.LeaveRequests
            .AsNoTracking()
            .Where(r =>
                r.CompanyId == companyId &&
                r.UserId == userId &&
                r.Type == LeaveType.LateArrivalPermission &&
                r.Status == RequestStatus.Approved &&
                r.StartDate == workDate)
            .SumAsync(r => r.PermissionMinutes ?? 0, ct);

        attendance.LateMinutes = AttendanceTimeCalculator.CalculateLateMinutes(
            attendance.CheckInUtc.Value,
            workDate,
            settings,
            approvedPermMinutes);

        await _db.SaveChangesAsync(ct);
    }

    private async Task SaveWithConcurrencyCheckAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw AppException.Conflict(
                ErrorCodes.ConcurrencyConflict,
                "The record was modified concurrently. Please refresh and try again.");
        }
    }

    private async Task<CompanySettings> GetSettingsAsync(Guid companyId, CancellationToken ct)
    {
        return await _db.CompanySettings.AsNoTracking().FirstOrDefaultAsync(s => s.CompanyId == companyId, ct)
            ?? throw AppException.NotFound("Company settings have not been initialized.");
    }

    private static void EnsureSufficientBalance(LeaveType type, LeaveBalance? balance, decimal requiredDays)
    {
        var remaining = type == LeaveType.AnnualLeave
            ? (balance?.AnnualTotalDays ?? 0m) - (balance?.AnnualUsedDays ?? 0m)
            : (balance?.SickTotalDays ?? 0m) - (balance?.SickUsedDays ?? 0m);

        if (remaining < requiredDays)
        {
            throw AppException.Unprocessable(
                ErrorCodes.InsufficientLeaveBalance,
                $"Insufficient leave balance. Available: {remaining} days, required: {requiredDays} days.");
        }
    }

    private static bool IsDateBasedLeave(LeaveType type) =>
        type is LeaveType.AnnualLeave or LeaveType.SickLeave or LeaveType.UnpaidLeave;

    private static bool IsPermission(LeaveType type) =>
        type is LeaveType.LateArrivalPermission or LeaveType.EarlyExitPermission;

    private static LeaveBalanceDto MapBalance(User user, int year, LeaveBalance? b)
    {
        var annTotal = b?.AnnualTotalDays ?? 0m;
        var annUsed = b?.AnnualUsedDays ?? 0m;
        var sickTotal = b?.SickTotalDays ?? 0m;
        var sickUsed = b?.SickUsedDays ?? 0m;

        return new LeaveBalanceDto(
            user.Id,
            user.FullName,
            user.Email,
            year,
            annTotal,
            annUsed,
            Math.Max(0m, annTotal - annUsed),
            sickTotal,
            sickUsed,
            Math.Max(0m, sickTotal - sickUsed));
    }

    private static LeaveRequestDto MapRequest(LeaveRequest r)
    {
        return new LeaveRequestDto(
            r.Id,
            r.UserId,
            r.User.FullName,
            r.User.Email,
            r.Type,
            r.Status,
            r.StartDate,
            r.EndDate,
            r.PermissionMinutes,
            r.DeductedDays,
            r.Reason,
            !string.IsNullOrWhiteSpace(r.AttachmentPath),
            r.AttachmentFileName,
            r.RejectionReason,
            r.CreatedAtUtc,
            r.ReviewedAtUtc);
    }
}
