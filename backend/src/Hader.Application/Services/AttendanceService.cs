using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Application.Presence;
using Hader.Domain.Common;
using Hader.Domain.Entities;
using Hader.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Hader.Application.Services;

public sealed class AttendanceService
{
    private readonly IHaderDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly AuthService _authService;
    private readonly IEnumerable<IPresenceVerifier> _presenceVerifiers;
    private readonly IAuditLogger _audit;

    public AttendanceService(
        IHaderDbContext db,
        ITenantContext tenant,
        IDateTimeProvider clock,
        AuthService authService,
        IEnumerable<IPresenceVerifier> presenceVerifiers,
        IAuditLogger audit)
    {
        _db = db;
        _tenant = tenant;
        _clock = clock;
        _authService = authService;
        _presenceVerifiers = presenceVerifiers;
        _audit = audit;
    }

    public async Task<AttendanceStatusDto> GetStatusAsync(Guid userId, CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var settings = await GetSettingsRequiredAsync(companyId, ct);
        var workDate = AttendanceTimeCalculator.GetWorkDate(now, settings.TimeZoneId);

        var holiday = await _db.Holidays.AsNoTracking()
            .FirstOrDefaultAsync(h => h.CompanyId == companyId && h.Date == workDate, ct);
        var isWeekend = settings.GetWeekendDaySet().Contains(workDate.DayOfWeek);

        var today = await _db.Attendances
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.UserId == userId && a.WorkDate == workDate, ct);

        return new AttendanceStatusDto(
            now,
            settings.TimeZoneId,
            workDate,
            holiday is not null,
            holiday?.Name,
            isWeekend,
            new OfficeGeofenceDto(
                settings.CompanyName,
                settings.OfficeLatitude,
                settings.OfficeLongitude,
                settings.AllowedRadiusMeters,
                settings.MaxAccuracyMeters,
                settings.WorkStartTime,
                settings.WorkEndTime,
                settings.LateGraceMinutes,
                settings.TimeZoneId),
            today is null ? null : MapToDto(today, workDate));
    }

    public async Task<AttendanceDto> CheckInAsync(
        Guid userId,
        Guid deviceId,
        CheckAttendanceRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        await _authService.VerifyAndConsumeAttendanceChallengeAsync(
            userId,
            deviceId,
            request.ChallengeId,
            ChallengePurpose.CheckIn,
            request.Signature,
            ipAddress,
            ct);

        var now = _clock.UtcNow;
        var settings = await GetSettingsRequiredAsync(companyId, ct);
        var distance = await VerifyPresenceAsync(request, settings, ct);

        var workDate = AttendanceTimeCalculator.GetWorkDate(now, settings.TimeZoneId);
        var existing = await _db.Attendances
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.UserId == userId && a.WorkDate == workDate, ct);

        if (existing is not null && existing.CheckInUtc.HasValue)
        {
            throw AppException.Conflict(ErrorCodes.AlreadyCheckedIn, "You have already checked in today.");
        }

        var approvedLatePermMinutes = await _db.LeaveRequests
            .AsNoTracking()
            .Where(r =>
                r.CompanyId == companyId &&
                r.UserId == userId &&
                r.Type == LeaveType.LateArrivalPermission &&
                r.Status == RequestStatus.Approved &&
                r.StartDate == workDate)
            .SumAsync(r => r.PermissionMinutes ?? 0, ct);

        var lateMinutes = AttendanceTimeCalculator.CalculateLateMinutes(now, workDate, settings, approvedLatePermMinutes);

        if (existing is null)
        {
            existing = new Attendance
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = userId,
                WorkDate = workDate
            };
            _db.Attendances.Add(existing);
        }

        existing.CheckInUtc = now;
        existing.CheckInLatitude = request.Latitude;
        existing.CheckInLongitude = request.Longitude;
        existing.CheckInAccuracyMeters = request.AccuracyMeters;
        existing.CheckInDistanceMeters = distance;
        existing.LateMinutes = lateMinutes;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw AppException.Conflict(ErrorCodes.AlreadyCheckedIn, "Duplicate check-in detected for today.");
        }

        await _audit.LogAsync(
            userId,
            "CHECK_IN",
            "Attendance",
            existing.Id.ToString(),
            null,
            new { workDate, distance, lateMinutes },
            ipAddress,
            ct,
            companyId);

        return MapToDto(existing, workDate);
    }

    public async Task<AttendanceDto> CheckOutAsync(
        Guid userId,
        Guid deviceId,
        CheckAttendanceRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        await _authService.VerifyAndConsumeAttendanceChallengeAsync(
            userId,
            deviceId,
            request.ChallengeId,
            ChallengePurpose.CheckOut,
            request.Signature,
            ipAddress,
            ct);

        var now = _clock.UtcNow;
        var settings = await GetSettingsRequiredAsync(companyId, ct);
        var distance = await VerifyPresenceAsync(request, settings, ct);

        var workDate = AttendanceTimeCalculator.GetWorkDate(now, settings.TimeZoneId);
        var attendance = await _db.Attendances
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.UserId == userId && a.WorkDate == workDate, ct);

        if (attendance is null || !attendance.CheckInUtc.HasValue)
        {
            throw AppException.Unprocessable(ErrorCodes.NotCheckedIn, "You must check in before checking out.");
        }

        if (attendance.CheckOutUtc.HasValue)
        {
            throw AppException.Conflict(ErrorCodes.AlreadyCheckedOut, "You have already checked out today.");
        }

        attendance.CheckOutUtc = now;
        attendance.CheckOutLatitude = request.Latitude;
        attendance.CheckOutLongitude = request.Longitude;
        attendance.CheckOutAccuracyMeters = request.AccuracyMeters;
        attendance.CheckOutDistanceMeters = distance;
        attendance.WorkedMinutes = AttendanceTimeCalculator.CalculateWorkedMinutes(attendance.CheckInUtc, attendance.CheckOutUtc);

        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            userId,
            "CHECK_OUT",
            "Attendance",
            attendance.Id.ToString(),
            null,
            new { workDate, distance, attendance.WorkedMinutes },
            ipAddress,
            ct,
            companyId);

        return MapToDto(attendance, workDate);
    }

    public async Task<PagedResult<AttendanceDto>> GetMyHistoryAsync(
        Guid userId,
        DateOnly? from,
        DateOnly? to,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var settings = await GetSettingsRequiredAsync(companyId, ct);
        var today = AttendanceTimeCalculator.GetWorkDate(_clock.UtcNow, settings.TimeZoneId);
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);

        var query = _db.Attendances
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId && a.UserId == userId);

        if (from.HasValue)
        {
            query = query.Where(a => a.WorkDate >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(a => a.WorkDate <= to.Value);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(a => a.WorkDate)
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .ToListAsync(ct);

        return new PagedResult<AttendanceDto>(
            items.Select(a => MapToDto(a, today)).ToList(),
            normPage,
            normSize,
            total);
    }

    public async Task<MonthlySummaryDto> GetMyMonthlySummaryAsync(Guid userId, int year, int month, CancellationToken ct)
    {
        if (year < 2020 || year > 2100 || month < 1 || month > 12)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "Invalid year or month.");
        }

        var companyId = _tenant.RequireCompanyId();
        var settings = await GetSettingsRequiredAsync(companyId, ct);
        var today = AttendanceTimeCalculator.GetWorkDate(_clock.UtcNow, settings.TimeZoneId);

        var monthStart = new DateOnly(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var effectiveEnd = monthEnd > today ? today : monthEnd;

        var holidayDates = (await _db.Holidays
            .AsNoTracking()
            .Where(h => h.CompanyId == companyId && h.Date >= monthStart && h.Date <= monthEnd)
            .Select(h => h.Date)
            .ToListAsync(ct))
            .ToHashSet();

        var weekendSet = settings.GetWeekendDaySet();
        var workingDaySet = AttendanceTimeCalculator.EnumerateWorkingDays(
            monthStart,
            effectiveEnd,
            weekendSet,
            holidayDates);

        var records = await _db.Attendances
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId && a.UserId == userId && a.WorkDate >= monthStart && a.WorkDate <= monthEnd)
            .ToListAsync(ct);

        var approvedLeaves = await _db.LeaveRequests
            .AsNoTracking()
            .Where(r =>
                r.CompanyId == companyId &&
                r.UserId == userId &&
                r.Status == RequestStatus.Approved &&
                (r.Type == LeaveType.AnnualLeave || r.Type == LeaveType.SickLeave || r.Type == LeaveType.UnpaidLeave) &&
                r.StartDate <= effectiveEnd &&
                r.EndDate >= monthStart)
            .ToListAsync(ct);

        var coveredDates = records
            .Where(r => r.CheckInUtc.HasValue)
            .Select(r => r.WorkDate)
            .ToHashSet();

        foreach (var leave in approvedLeaves)
        {
            var s = leave.StartDate < monthStart ? monthStart : leave.StartDate;
            var e = leave.EndDate > effectiveEnd ? effectiveEnd : leave.EndDate;
            for (var d = s; d <= e; d = d.AddDays(1))
            {
                if (workingDaySet.Contains(d))
                {
                    coveredDates.Add(d);
                }
            }
        }

        var expectedWorkingDays = workingDaySet.Count;
        var presentDays = records.Count(r => r.CheckInUtc.HasValue);
        var lateMinutes = records.Sum(r => r.LateMinutes);
        var workedMinutes = records.Sum(r => r.WorkedMinutes ?? 0);
        var missingCheckOutDays = records.Count(r => r.CheckInUtc.HasValue && !r.CheckOutUtc.HasValue && r.WorkDate < today);
        var absentDays = Math.Max(0, expectedWorkingDays - coveredDates.Count);

        return new MonthlySummaryDto(year, month, expectedWorkingDays, presentDays, absentDays, lateMinutes, workedMinutes, missingCheckOutDays);
    }

    private async Task<double> VerifyPresenceAsync(CheckAttendanceRequest request, CompanySettings settings, CancellationToken ct)
    {
        var signals = new PresenceSignals(
            request.Latitude,
            request.Longitude,
            request.AccuracyMeters,
            request.IsMockLocation,
            request.WifiBssid,
            request.BleBeaconId);

        double distance = 0;
        foreach (var verifier in _presenceVerifiers)
        {
            var result = await verifier.VerifyAsync(signals, settings, ct);
            distance = result.DistanceMeters;
            if (!result.IsVerified)
            {
                throw AppException.Unprocessable(
                    result.FailureErrorCode ?? ErrorCodes.OutsideGeofence,
                    result.FailureMessage ?? "Presence verification failed.");
            }
        }

        return distance;
    }

    private async Task<CompanySettings> GetSettingsRequiredAsync(Guid companyId, CancellationToken ct)
    {
        return await _db.CompanySettings.AsNoTracking().FirstOrDefaultAsync(s => s.CompanyId == companyId, ct)
            ?? throw AppException.NotFound("Company settings have not been initialized.");
    }

    private static AttendanceDto MapToDto(Attendance a, DateOnly today)
    {
        return new AttendanceDto(
            a.Id,
            a.WorkDate,
            a.CheckInUtc,
            a.CheckOutUtc,
            a.CheckInDistanceMeters,
            a.CheckOutDistanceMeters,
            a.LateMinutes,
            a.WorkedMinutes,
            a.IsManuallyEdited,
            a.CheckInUtc.HasValue && !a.CheckOutUtc.HasValue && a.WorkDate < today);
    }
}
