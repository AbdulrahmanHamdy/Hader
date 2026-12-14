using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Common;
using Hader.Domain.Entities;
using Hader.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Hader.Application.Services;

public sealed class CorrectionService
{
    private readonly IHaderDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditLogger _audit;
    private readonly NotificationService _notifications;

    public CorrectionService(
        IHaderDbContext db,
        IDateTimeProvider clock,
        IAuditLogger audit,
        NotificationService notifications)
    {
        _db = db;
        _clock = clock;
        _audit = audit;
        _notifications = notifications;
    }

    public async Task<PagedResult<CorrectionRequestDto>> GetMyRequestsAsync(
        Guid userId,
        RequestStatus? status,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);
        var query = _db.CorrectionRequests
            .AsNoTracking()
            .Include(r => r.User)
            .Where(r => r.UserId == userId);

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

        return new PagedResult<CorrectionRequestDto>(items.Select(MapDto).ToList(), normPage, normSize, total);
    }

    public async Task<CorrectionRequestDto> CreateRequestAsync(
        Guid userId,
        CreateCorrectionRequestDto request,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var settings = await GetSettingsAsync(ct);
        var today = AttendanceTimeCalculator.GetWorkDate(now, settings.TimeZoneId);

        var maxDays = Math.Max(1, settings.CorrectionMaxDaysBack);
        if (request.WorkDate > today || request.WorkDate < today.AddDays(-maxDays))
        {
            throw AppException.Unprocessable(
                ErrorCodes.CorrectionWindowExpired,
                $"Corrections can only be requested for the last {maxDays} days.");
        }

        var hasPending = await _db.CorrectionRequests
            .AsNoTracking()
            .AnyAsync(c => c.UserId == userId && c.WorkDate == request.WorkDate && c.Status == RequestStatus.Pending, ct);

        if (hasPending)
        {
            throw AppException.Conflict(
                ErrorCodes.PendingCorrectionExists,
                "A pending correction request already exists for this date.");
        }

        var proposedIn = request.ProposedCheckInUtc.HasValue
            ? DateTime.SpecifyKind(request.ProposedCheckInUtc.Value, DateTimeKind.Utc)
            : (DateTime?)null;
        var proposedOut = request.ProposedCheckOutUtc.HasValue
            ? DateTime.SpecifyKind(request.ProposedCheckOutUtc.Value, DateTimeKind.Utc)
            : (DateTime?)null;

        if (proposedIn.HasValue && AttendanceTimeCalculator.GetWorkDate(proposedIn.Value, settings.TimeZoneId) != request.WorkDate)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "Proposed check-in time must fall on the selected work date.");
        }

        if (proposedOut.HasValue && AttendanceTimeCalculator.GetWorkDate(proposedOut.Value, settings.TimeZoneId) != request.WorkDate)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "Proposed check-out time must fall on the selected work date.");
        }

        var existingAtt = await _db.Attendances
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.UserId == userId && a.WorkDate == request.WorkDate, ct);

        var effectiveIn = proposedIn ?? existingAtt?.CheckInUtc;
        var effectiveOut = proposedOut ?? existingAtt?.CheckOutUtc;

        if (effectiveOut.HasValue && !effectiveIn.HasValue)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "Check-out cannot exist without a check-in time.");
        }

        if (effectiveIn.HasValue && effectiveOut.HasValue && effectiveOut.Value < effectiveIn.Value)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "Check-out time cannot be earlier than check-in time.");
        }

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw AppException.NotFound("User not found.");

        var entity = new CorrectionRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            AttendanceId = existingAtt?.Id,
            WorkDate = request.WorkDate,
            OriginalCheckInUtc = existingAtt?.CheckInUtc,
            OriginalCheckOutUtc = existingAtt?.CheckOutUtc,
            ProposedCheckInUtc = proposedIn,
            ProposedCheckOutUtc = proposedOut,
            Reason = request.Reason.Trim(),
            Status = RequestStatus.Pending,
            CreatedAtUtc = now,
            Version = 1
        };

        _db.CorrectionRequests.Add(entity);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw AppException.Conflict(
                ErrorCodes.PendingCorrectionExists,
                "A pending correction request already exists for this date.");
        }

        await _audit.LogAsync(
            userId,
            "CORRECTION_REQUEST_CREATED",
            "CorrectionRequest",
            entity.Id.ToString(),
            null,
            new { entity.WorkDate, entity.ProposedCheckInUtc, entity.ProposedCheckOutUtc },
            ipAddress,
            ct);

        await _notifications.NotifyAdminsAsync(
            NotificationType.CorrectionSubmitted,
            "New Attendance Correction",
            "A new attendance correction request is awaiting review.",
            "CorrectionRequest",
            entity.Id,
            ct);

        entity.User = user;
        return MapDto(entity);
    }

    public async Task<CorrectionRequestDto> CancelMyRequestAsync(
        Guid userId,
        Guid requestId,
        string? ipAddress,
        CancellationToken ct)
    {
        var entity = await _db.CorrectionRequests
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == requestId && r.UserId == userId, ct)
            ?? throw AppException.NotFound("Correction request not found.");

        if (entity.Status != RequestStatus.Pending)
        {
            throw AppException.Conflict(ErrorCodes.Conflict, "Only pending correction requests can be cancelled.");
        }

        entity.Status = RequestStatus.Cancelled;
        entity.Version++;
        await SaveWithConcurrencyCheckAsync(ct);

        await _audit.LogAsync(userId, "CORRECTION_REQUEST_CANCELLED", "CorrectionRequest", entity.Id.ToString(), null, null, ipAddress, ct);
        return MapDto(entity);
    }

    public async Task<PagedResult<CorrectionRequestDto>> GetAdminRequestsAsync(
        Guid? employeeId,
        RequestStatus? status,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);
        var query = _db.CorrectionRequests
            .AsNoTracking()
            .Include(r => r.User)
            .AsQueryable();

        if (employeeId.HasValue)
        {
            query = query.Where(r => r.UserId == employeeId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(r => r.Status == RequestStatus.Pending ? 0 : 1)
            .ThenByDescending(r => r.CreatedAtUtc)
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .ToListAsync(ct);

        return new PagedResult<CorrectionRequestDto>(items.Select(MapDto).ToList(), normPage, normSize, total);
    }

    public async Task<CorrectionRequestDto> ApproveAsync(
        Guid adminId,
        Guid requestId,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var settings = await GetSettingsAsync(ct);

        var entity = await _db.CorrectionRequests
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw AppException.NotFound("Correction request not found.");

        if (entity.Status != RequestStatus.Pending)
        {
            throw AppException.Conflict(ErrorCodes.ConcurrencyConflict, "This correction request has already been processed.");
        }

        var attendance = await _db.Attendances
            .FirstOrDefaultAsync(a => a.UserId == entity.UserId && a.WorkDate == entity.WorkDate, ct);

        object? oldAttSnapshot = null;
        if (attendance is null)
        {
            attendance = new Attendance
            {
                Id = Guid.NewGuid(),
                UserId = entity.UserId,
                WorkDate = entity.WorkDate
            };
            _db.Attendances.Add(attendance);
        }
        else
        {
            oldAttSnapshot = new
            {
                attendance.CheckInUtc,
                attendance.CheckOutUtc,
                attendance.LateMinutes,
                attendance.WorkedMinutes
            };
        }

        if (entity.ProposedCheckInUtc.HasValue)
        {
            attendance.CheckInUtc = DateTime.SpecifyKind(entity.ProposedCheckInUtc.Value, DateTimeKind.Utc);
        }

        if (entity.ProposedCheckOutUtc.HasValue)
        {
            attendance.CheckOutUtc = DateTime.SpecifyKind(entity.ProposedCheckOutUtc.Value, DateTimeKind.Utc);
        }

        if (attendance.CheckOutUtc.HasValue && !attendance.CheckInUtc.HasValue)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "Check-out cannot exist without a check-in time.");
        }

        if (attendance.CheckInUtc.HasValue && attendance.CheckOutUtc.HasValue &&
            attendance.CheckOutUtc.Value < attendance.CheckInUtc.Value)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "Check-out time cannot be earlier than check-in time.");
        }

        var approvedLatePermMinutes = await _db.LeaveRequests
            .AsNoTracking()
            .Where(r =>
                r.UserId == entity.UserId &&
                r.Type == LeaveType.LateArrivalPermission &&
                r.Status == RequestStatus.Approved &&
                r.StartDate == entity.WorkDate)
            .SumAsync(r => r.PermissionMinutes ?? 0, ct);

        attendance.LateMinutes = attendance.CheckInUtc.HasValue
            ? AttendanceTimeCalculator.CalculateLateMinutes(attendance.CheckInUtc.Value, attendance.WorkDate, settings, approvedLatePermMinutes)
            : 0;
        attendance.WorkedMinutes = AttendanceTimeCalculator.CalculateWorkedMinutes(attendance.CheckInUtc, attendance.CheckOutUtc);
        attendance.IsManuallyEdited = true;
        attendance.ManualEditReason = entity.Reason;
        attendance.LastEditedById = adminId;
        attendance.LastEditedAtUtc = now;

        entity.AttendanceId = attendance.Id;
        entity.Status = RequestStatus.Approved;
        entity.ReviewedById = adminId;
        entity.ReviewedAtUtc = now;
        entity.Version++;

        await SaveWithConcurrencyCheckAsync(ct);

        await _audit.LogAsync(
            adminId,
            "CORRECTION_REQUEST_APPROVED",
            "Attendance",
            attendance.Id.ToString(),
            oldAttSnapshot,
            new
            {
                CorrectionRequestId = entity.Id,
                attendance.CheckInUtc,
                attendance.CheckOutUtc,
                attendance.LateMinutes,
                attendance.WorkedMinutes,
                entity.Reason
            },
            ipAddress,
            ct);

        await _notifications.NotifyUserAsync(
            entity.UserId,
            NotificationType.CorrectionReviewed,
            "Correction Request Approved",
            "Your attendance correction request has been approved.",
            "CorrectionRequest",
            entity.Id,
            ct);

        return MapDto(entity);
    }

    public async Task<CorrectionRequestDto> RejectAsync(
        Guid adminId,
        Guid requestId,
        string reason,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var entity = await _db.CorrectionRequests
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw AppException.NotFound("Correction request not found.");

        if (entity.Status != RequestStatus.Pending)
        {
            throw AppException.Conflict(ErrorCodes.ConcurrencyConflict, "This correction request has already been processed.");
        }

        entity.Status = RequestStatus.Rejected;
        entity.ReviewedById = adminId;
        entity.ReviewedAtUtc = now;
        entity.RejectionReason = reason.Trim();
        entity.Version++;

        await SaveWithConcurrencyCheckAsync(ct);

        await _audit.LogAsync(
            adminId,
            "CORRECTION_REQUEST_REJECTED",
            "CorrectionRequest",
            entity.Id.ToString(),
            new { Status = RequestStatus.Pending },
            new { Status = RequestStatus.Rejected, entity.RejectionReason },
            ipAddress,
            ct);

        await _notifications.NotifyUserAsync(
            entity.UserId,
            NotificationType.CorrectionReviewed,
            "Correction Request Updated",
            "Your attendance correction request has been reviewed.",
            "CorrectionRequest",
            entity.Id,
            ct);

        return MapDto(entity);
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
                "The correction request was modified concurrently. Please refresh and try again.");
        }
    }

    private async Task<CompanySettings> GetSettingsAsync(CancellationToken ct)
    {
        return await _db.CompanySettings.AsNoTracking().FirstOrDefaultAsync(s => s.Id == 1, ct)
            ?? throw AppException.NotFound("Company settings have not been initialized.");
    }

    private static CorrectionRequestDto MapDto(CorrectionRequest r)
    {
        return new CorrectionRequestDto(
            r.Id,
            r.UserId,
            r.User.FullName,
            r.User.Email,
            r.AttendanceId,
            r.WorkDate,
            r.OriginalCheckInUtc,
            r.OriginalCheckOutUtc,
            r.ProposedCheckInUtc,
            r.ProposedCheckOutUtc,
            r.Reason,
            r.Status,
            r.RejectionReason,
            r.CreatedAtUtc,
            r.ReviewedAtUtc);
    }
}
