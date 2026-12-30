using System.Security.Cryptography;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Common;
using Hader.Domain.Entities;
using Hader.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Hader.Application.Services;

public sealed class AdminService
{
    private readonly IHaderDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IPasswordService _passwords;
    private readonly IAuditLogger _audit;
    private readonly IRevocationCache _revocationCache;
    private readonly IExcelExportService _excel;

    public AdminService(
        IHaderDbContext db,
        ITenantContext tenant,
        IDateTimeProvider clock,
        IPasswordService passwords,
        IAuditLogger audit,
        IRevocationCache revocationCache,
        IExcelExportService excel)
    {
        _db = db;
        _tenant = tenant;
        _clock = clock;
        _passwords = passwords;
        _audit = audit;
        _revocationCache = revocationCache;
        _excel = excel;
    }

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var settings = await GetSettingsEntityAsync(companyId, ct);
        var today = AttendanceTimeCalculator.GetWorkDate(_clock.UtcNow, settings.TimeZoneId);

        var activeEmployees = await _db.Users
            .AsNoTracking()
            .CountAsync(u => u.CompanyId == companyId && u.IsActive && u.Role == UserRole.Employee, ct);

        var todayAttendances = await _db.Attendances
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId && a.WorkDate == today && a.User.Role == UserRole.Employee && a.User.IsActive)
            .ToListAsync(ct);

        var presentCount = todayAttendances.Count(a => a.CheckInUtc.HasValue);
        var lateCount = todayAttendances.Count(a => a.LateMinutes > 0);
        var checkedOutCount = todayAttendances.Count(a => a.CheckOutUtc.HasValue);

        var holidayToday = await _db.Holidays.AsNoTracking().AnyAsync(h => h.CompanyId == companyId && h.Date == today, ct);
        var isWeekend = settings.GetWeekendDaySet().Contains(today.DayOfWeek);
        var onApprovedLeaveToday = await _db.LeaveRequests
            .AsNoTracking()
            .Where(r =>
                r.CompanyId == companyId &&
                r.Status == RequestStatus.Approved &&
                (r.Type == LeaveType.AnnualLeave || r.Type == LeaveType.SickLeave || r.Type == LeaveType.UnpaidLeave) &&
                r.StartDate <= today &&
                r.EndDate >= today &&
                r.User.IsActive &&
                r.User.Role == UserRole.Employee)
            .Select(r => r.UserId)
            .Distinct()
            .ToListAsync(ct);

        var presentOrOnLeaveCount = todayAttendances
            .Where(a => a.CheckInUtc.HasValue)
            .Select(a => a.UserId)
            .Concat(onApprovedLeaveToday)
            .Distinct()
            .Count();

        var absentCount = (holidayToday || isWeekend) ? 0 : Math.Max(0, activeEmployees - presentOrOnLeaveCount);

        var missingPrevious = await _db.Attendances
            .AsNoTracking()
            .CountAsync(a => a.CompanyId == companyId && a.WorkDate < today && a.CheckInUtc != null && a.CheckOutUtc == null, ct);

        return new DashboardDto(today, activeEmployees, presentCount, lateCount, absentCount, checkedOutCount, missingPrevious);
    }

    public async Task<PagedResult<EmployeeListDto>> GetEmployeesAsync(
        string? search,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);

        var query = _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId && u.Role == UserRole.Employee);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term) ||
                (u.JobTitle != null && u.JobTitle.ToLower().Contains(term)));
        }

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(u => u.FullName)
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .Select(u => new EmployeeListDto(
                u.Id,
                u.FullName,
                u.Email,
                u.Phone,
                u.Role,
                u.JobTitle,
                u.IsActive,
                u.MustChangePassword,
                u.Devices.Any(d => d.IsActive),
                u.CreatedAtUtc))
            .ToListAsync(ct);

        return new PagedResult<EmployeeListDto>(items, normPage, normSize, total);
    }

    public async Task<EmployeeDetailDto> GetEmployeeByIdAsync(Guid id, CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.Devices.Where(d => d.IsActive))
            .FirstOrDefaultAsync(u => u.CompanyId == companyId && u.Role == UserRole.Employee && u.Id == id, ct)
            ?? throw AppException.NotFound("Employee not found.");

        return MapEmployeeDetail(user);
    }

    public async Task<EmployeeDetailDto> CreateEmployeeAsync(
        Guid actorId,
        CreateEmployeeRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        if (request.Role != UserRole.Employee)
        {
            throw AppException.Forbidden(ErrorCodes.AdminLimitReached, "Company administrators can only create Employee accounts.");
        }

        var now = _clock.UtcNow;
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == email, ct))
        {
            throw AppException.Conflict(ErrorCodes.Conflict, "A user with this email already exists.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = request.Phone?.Trim(),
            Role = UserRole.Employee,
            JobTitle = request.JobTitle?.Trim(),
            IsActive = true,
            MustChangePassword = true,
            CreatedAtUtc = now
        };
        user.PasswordHash = _passwords.HashPassword(user, request.TemporaryPassword);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            actorId,
            "USER_CREATED",
            "User",
            user.Id.ToString(),
            null,
            new { user.FullName, user.Email, user.Role, user.JobTitle },
            ipAddress,
            ct,
            companyId);

        return MapEmployeeDetail(user);
    }

    public async Task<EmployeeDetailDto> UpdateEmployeeAsync(
        Guid actorId,
        Guid id,
        UpdateEmployeeRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        if (request.Role != UserRole.Employee)
        {
            throw AppException.Forbidden(ErrorCodes.AdminLimitReached, "Company administrators cannot assign administrative roles.");
        }

        var now = _clock.UtcNow;
        var user = await _db.Users
            .Include(u => u.Devices.Where(d => d.IsActive))
            .FirstOrDefaultAsync(u => u.CompanyId == companyId && u.Role == UserRole.Employee && u.Id == id, ct)
            ?? throw AppException.NotFound("Employee not found.");

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == normalizedEmail && u.Id != id, ct))
        {
            throw AppException.Conflict(ErrorCodes.Conflict, "Another user already uses this email.");
        }

        var oldSnapshot = new { user.FullName, user.Email, user.Phone, user.Role, user.JobTitle };

        user.FullName = request.FullName.Trim();
        user.Email = normalizedEmail;
        user.Phone = request.Phone?.Trim();
        user.Role = UserRole.Employee;
        user.JobTitle = request.JobTitle?.Trim();
        user.UpdatedAtUtc = now;

        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            actorId,
            "USER_UPDATED",
            "User",
            user.Id.ToString(),
            oldSnapshot,
            new { user.FullName, user.Email, user.Phone, user.Role, user.JobTitle },
            ipAddress,
            ct,
            companyId);

        return MapEmployeeDetail(user);
    }

    public async Task<EmployeeDetailDto> UpdateEmployeeStatusAsync(
        Guid actorId,
        Guid id,
        UpdateEmployeeStatusRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        if (actorId == id && !request.IsActive)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "You cannot deactivate your own account.");
        }

        var now = _clock.UtcNow;
        var user = await _db.Users
            .Include(u => u.Devices.Where(d => d.IsActive))
            .FirstOrDefaultAsync(u => u.CompanyId == companyId && u.Role == UserRole.Employee && u.Id == id, ct)
            ?? throw AppException.NotFound("Employee not found.");

        var oldActive = user.IsActive;
        user.IsActive = request.IsActive;
        user.UpdatedAtUtc = now;

        if (!request.IsActive)
        {
            await RevokeUserTokensAsync(id, now, ct);
        }

        await _db.SaveChangesAsync(ct);
        _revocationCache.InvalidateUser(id);

        await _audit.LogAsync(
            actorId,
            request.IsActive ? "USER_ACTIVATED" : "USER_DEACTIVATED",
            "User",
            id.ToString(),
            new { IsActive = oldActive },
            new { request.IsActive },
            ipAddress,
            ct,
            companyId);

        return MapEmployeeDetail(user);
    }

    public async Task ResetEmployeePasswordAsync(
        Guid actorId,
        Guid id,
        ResetPasswordRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var user = await _db.Users.FirstOrDefaultAsync(u => u.CompanyId == companyId && u.Role == UserRole.Employee && u.Id == id, ct)
            ?? throw AppException.NotFound("Employee not found.");

        user.PasswordHash = _passwords.HashPassword(user, request.TemporaryPassword);
        user.MustChangePassword = true;
        user.AccessFailedCount = 0;
        user.LockoutEndUtc = null;
        user.UpdatedAtUtc = now;

        await RevokeUserTokensAsync(id, now, ct);
        await _db.SaveChangesAsync(ct);
        _revocationCache.InvalidateUser(id);

        await _audit.LogAsync(actorId, "USER_PASSWORD_RESET", "User", id.ToString(), null, new { MustChangePassword = true }, ipAddress, ct, companyId);
    }

    public async Task ResetEmployeeDeviceAsync(Guid actorId, Guid id, string? ipAddress, CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var user = await _db.Users
            .Include(u => u.Devices.Where(d => d.IsActive))
            .FirstOrDefaultAsync(u => u.CompanyId == companyId && u.Role == UserRole.Employee && u.Id == id, ct)
            ?? throw AppException.NotFound("Employee not found.");

        var revokedIds = new List<Guid>();
        foreach (var device in user.Devices.Where(d => d.IsActive))
        {
            device.IsActive = false;
            device.RevokedAtUtc = now;
            revokedIds.Add(device.Id);
        }

        await RevokeUserTokensAsync(id, now, ct);
        await _db.SaveChangesAsync(ct);
        _revocationCache.InvalidateUser(id);

        await _audit.LogAsync(actorId, "DEVICE_RESET", "User", id.ToString(), null, new { RevokedDeviceIds = revokedIds }, ipAddress, ct, companyId);
    }

    public async Task<RecoveryCodesResponse> RegenerateRecoveryCodesAsync(Guid adminId, string? ipAddress, CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var admin = await _db.Users.FirstOrDefaultAsync(u => u.CompanyId == companyId && u.Id == adminId && u.Role == UserRole.Admin, ct)
            ?? throw AppException.Forbidden(ErrorCodes.RecoveryNotAllowed, "Only company admins can generate recovery codes.");

        var existingUnused = await _db.RecoveryCodes
            .Where(rc => rc.CompanyId == companyId && rc.UserId == adminId && rc.UsedAtUtc == null)
            .ToListAsync(ct);

        foreach (var oldCode in existingUnused)
        {
            oldCode.UsedAtUtc = now;
        }

        var plainCodes = new List<string>(8);
        for (var i = 0; i < 8; i++)
        {
            var code = GenerateReadableCode();
            plainCodes.Add(code);
            _db.RecoveryCodes.Add(new RecoveryCode
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = adminId,
                CodeHash = _passwords.HashPassword(admin, code),
                CreatedAtUtc = now
            });
        }

        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(adminId, "RECOVERY_CODES_REGENERATED", "User", adminId.ToString(), null, new { Count = plainCodes.Count }, ipAddress, ct, companyId);

        return new RecoveryCodesResponse(plainCodes);
    }

    public async Task<CompanySettingsDto> GetSettingsAsync(CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var settings = await GetSettingsEntityAsync(companyId, ct);
        return MapSettings(settings);
    }

    public async Task<CompanySettingsDto> UpdateSettingsAsync(
        Guid actorId,
        UpdateCompanySettingsRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var settings = await _db.CompanySettings.FirstOrDefaultAsync(s => s.CompanyId == companyId, ct)
            ?? throw AppException.NotFound("Company settings not found.");

        var oldSnapshot = MapSettings(settings);

        settings.CompanyName = request.CompanyName.Trim();
        settings.OfficeLatitude = request.OfficeLatitude;
        settings.OfficeLongitude = request.OfficeLongitude;
        settings.AllowedRadiusMeters = request.AllowedRadiusMeters;
        settings.MaxAccuracyMeters = request.MaxAccuracyMeters;
        settings.WorkStartTime = request.WorkStartTime;
        settings.WorkEndTime = request.WorkEndTime;
        settings.LateGraceMinutes = request.LateGraceMinutes;
        settings.WeekendDays = string.Join(',', request.WeekendDays.Distinct().OrderBy(x => x));
        settings.TimeZoneId = request.TimeZoneId.Trim();
        settings.CorrectionMaxDaysBack = request.CorrectionMaxDaysBack;
        settings.UpdatedAtUtc = _clock.UtcNow;

        var company = await _db.Companies.FirstOrDefaultAsync(c => c.Id == companyId, ct);
        if (company is not null)
        {
            company.Name = settings.CompanyName;
            company.UpdatedAtUtc = settings.UpdatedAtUtc;
        }

        await _db.SaveChangesAsync(ct);

        var newSnapshot = MapSettings(settings);
        await _audit.LogAsync(actorId, "SETTINGS_UPDATED", "CompanySettings", settings.Id.ToString(), oldSnapshot, newSnapshot, ipAddress, ct, companyId);

        return newSnapshot;
    }

    public async Task<IReadOnlyList<HolidayDto>> GetHolidaysAsync(int? year, CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var query = _db.Holidays.AsNoTracking().Where(h => h.CompanyId == companyId);
        if (year.HasValue)
        {
            var start = new DateOnly(year.Value, 1, 1);
            var end = new DateOnly(year.Value, 12, 31);
            query = query.Where(h => h.Date >= start && h.Date <= end);
        }

        return await query
            .OrderBy(h => h.Date)
            .Select(h => new HolidayDto(h.Id, h.Date, h.Name))
            .ToListAsync(ct);
    }

    public async Task<HolidayDto> CreateHolidayAsync(Guid actorId, CreateHolidayRequest request, string? ipAddress, CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        if (await _db.Holidays.AnyAsync(h => h.CompanyId == companyId && h.Date == request.Date, ct))
        {
            throw AppException.Conflict(ErrorCodes.Conflict, "A holiday already exists for this date.");
        }

        var holiday = new Holiday
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Date = request.Date,
            Name = request.Name.Trim(),
            CreatedAtUtc = _clock.UtcNow
        };

        _db.Holidays.Add(holiday);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(actorId, "HOLIDAY_CREATED", "Holiday", holiday.Id.ToString(), null, new { holiday.Date, holiday.Name }, ipAddress, ct, companyId);
        return new HolidayDto(holiday.Id, holiday.Date, holiday.Name);
    }

    public async Task DeleteHolidayAsync(Guid actorId, Guid id, string? ipAddress, CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var holiday = await _db.Holidays.FirstOrDefaultAsync(h => h.CompanyId == companyId && h.Id == id, ct)
            ?? throw AppException.NotFound("Holiday not found.");

        _db.Holidays.Remove(holiday);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(actorId, "HOLIDAY_DELETED", "Holiday", id.ToString(), new { holiday.Date, holiday.Name }, null, ipAddress, ct, companyId);
    }

    public async Task<PagedResult<AttendanceAdminListDto>> GetAttendanceAsync(
        Guid? employeeId,
        DateOnly? from,
        DateOnly? to,
        bool missingCheckOutOnly,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var settings = await GetSettingsEntityAsync(companyId, ct);
        var today = AttendanceTimeCalculator.GetWorkDate(_clock.UtcNow, settings.TimeZoneId);
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);

        var query = _db.Attendances
            .AsNoTracking()
            .Include(a => a.User)
            .Where(a => a.CompanyId == companyId);

        if (employeeId.HasValue)
        {
            query = query.Where(a => a.UserId == employeeId.Value);
        }

        if (from.HasValue)
        {
            query = query.Where(a => a.WorkDate >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(a => a.WorkDate <= to.Value);
        }

        if (missingCheckOutOnly)
        {
            query = query.Where(a => a.CheckInUtc != null && a.CheckOutUtc == null && a.WorkDate < today);
        }

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(a => a.WorkDate)
            .ThenBy(a => a.User.FullName)
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .ToListAsync(ct);

        var items = rows.Select(a => new AttendanceAdminListDto(
            a.Id,
            a.UserId,
            a.User.FullName,
            a.User.Email,
            a.WorkDate,
            a.CheckInUtc,
            a.CheckOutUtc,
            a.LateMinutes,
            a.WorkedMinutes,
            a.IsManuallyEdited,
            a.CheckInUtc.HasValue && !a.CheckOutUtc.HasValue && a.WorkDate < today)).ToList();

        return new PagedResult<AttendanceAdminListDto>(items, normPage, normSize, total);
    }

    public async Task<AttendanceDetailDto> GetAttendanceByIdAsync(Guid id, CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var settings = await GetSettingsEntityAsync(companyId, ct);
        var today = AttendanceTimeCalculator.GetWorkDate(_clock.UtcNow, settings.TimeZoneId);

        var a = await _db.Attendances
            .AsNoTracking()
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct)
            ?? throw AppException.NotFound("Attendance record not found.");

        return MapAttendanceDetail(a, today);
    }

    public async Task<AttendanceDetailDto> ManualEditAttendanceAsync(
        Guid actorId,
        Guid id,
        ManualEditAttendanceRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var settings = await GetSettingsEntityAsync(companyId, ct);
        var today = AttendanceTimeCalculator.GetWorkDate(now, settings.TimeZoneId);

        var attendance = await _db.Attendances
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.Id == id, ct)
            ?? throw AppException.NotFound("Attendance record not found.");

        return await ApplyManualEditAsync(
            companyId,
            actorId,
            attendance,
            attendance.User,
            request.CheckInUtc,
            request.CheckOutUtc,
            request.Reason,
            "ATTENDANCE_MANUALLY_EDITED",
            settings,
            today,
            now,
            ipAddress,
            ct);
    }

    public async Task<AttendanceDetailDto> ManualUpsertAttendanceAsync(
        Guid actorId,
        ManualUpsertAttendanceRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var settings = await GetSettingsEntityAsync(companyId, ct);
        var today = AttendanceTimeCalculator.GetWorkDate(now, settings.TimeZoneId);

        var employee = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.CompanyId == companyId && u.Id == request.UserId && u.Role == UserRole.Employee, ct)
            ?? throw AppException.NotFound("Employee not found.");

        var attendance = await _db.Attendances
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.UserId == request.UserId && a.WorkDate == request.WorkDate, ct);

        var action = "ATTENDANCE_MANUALLY_EDITED";
        if (attendance is null)
        {
            attendance = new Attendance
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = employee.Id,
                WorkDate = request.WorkDate
            };
            _db.Attendances.Add(attendance);
            action = "ATTENDANCE_MANUALLY_CREATED";
        }

        return await ApplyManualEditAsync(
            companyId,
            actorId,
            attendance,
            employee,
            request.CheckInUtc,
            request.CheckOutUtc,
            request.Reason,
            action,
            settings,
            today,
            now,
            ipAddress,
            ct);
    }

    private async Task<AttendanceDetailDto> ApplyManualEditAsync(
        Guid companyId,
        Guid actorId,
        Attendance attendance,
        User employee,
        DateTime? checkInUtc,
        DateTime? checkOutUtc,
        string reason,
        string auditAction,
        CompanySettings settings,
        DateOnly today,
        DateTime now,
        string? ipAddress,
        CancellationToken ct)
    {
        var oldSnapshot = attendance.CheckInUtc.HasValue || attendance.CheckOutUtc.HasValue
            ? new
            {
                attendance.CheckInUtc,
                attendance.CheckOutUtc,
                attendance.LateMinutes,
                attendance.WorkedMinutes
            }
            : null;

        attendance.CheckInUtc = checkInUtc.HasValue ? DateTime.SpecifyKind(checkInUtc.Value, DateTimeKind.Utc) : null;
        attendance.CheckOutUtc = checkOutUtc.HasValue ? DateTime.SpecifyKind(checkOutUtc.Value, DateTimeKind.Utc) : null;

        var approvedPermMinutes = await _db.LeaveRequests
            .AsNoTracking()
            .Where(r =>
                r.CompanyId == companyId &&
                r.UserId == attendance.UserId &&
                r.Type == LeaveType.LateArrivalPermission &&
                r.Status == RequestStatus.Approved &&
                r.StartDate == attendance.WorkDate)
            .SumAsync(r => r.PermissionMinutes ?? 0, ct);

        attendance.LateMinutes = attendance.CheckInUtc.HasValue
            ? AttendanceTimeCalculator.CalculateLateMinutes(attendance.CheckInUtc.Value, attendance.WorkDate, settings, approvedPermMinutes)
            : 0;
        attendance.WorkedMinutes = AttendanceTimeCalculator.CalculateWorkedMinutes(attendance.CheckInUtc, attendance.CheckOutUtc);
        attendance.IsManuallyEdited = true;
        attendance.ManualEditReason = reason.Trim();
        attendance.LastEditedById = actorId;
        attendance.LastEditedAtUtc = now;

        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            actorId,
            auditAction,
            "Attendance",
            attendance.Id.ToString(),
            oldSnapshot,
            new
            {
                attendance.UserId,
                attendance.WorkDate,
                attendance.CheckInUtc,
                attendance.CheckOutUtc,
                attendance.LateMinutes,
                attendance.WorkedMinutes,
                attendance.ManualEditReason
            },
            ipAddress,
            ct,
            companyId);

        return MapAttendanceDetail(attendance, today, employee);
    }

    public async Task<IReadOnlyList<EmployeeMonthlyReportDto>> GetMonthlyReportAsync(
        int year,
        int month,
        Guid? employeeId,
        CancellationToken ct)
    {
        if (year < 2020 || year > 2100 || month < 1 || month > 12)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "Invalid year or month.");
        }

        var companyId = _tenant.RequireCompanyId();
        var settings = await GetSettingsEntityAsync(companyId, ct);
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

        var workingDaySet = AttendanceTimeCalculator.EnumerateWorkingDays(
            monthStart,
            effectiveEnd,
            settings.GetWeekendDaySet(),
            holidayDates);
        var expectedWorkingDays = workingDaySet.Count;

        var usersQuery = _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId && u.Role == UserRole.Employee);

        if (employeeId.HasValue)
        {
            usersQuery = usersQuery.Where(u => u.Id == employeeId.Value);
        }
        else
        {
            usersQuery = usersQuery.Where(u => u.IsActive);
        }

        var employees = await usersQuery.OrderBy(u => u.FullName).ToListAsync(ct);
        var empIds = employees.Select(e => e.Id).ToList();

        var attendances = await _db.Attendances
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId && empIds.Contains(a.UserId) && a.WorkDate >= monthStart && a.WorkDate <= monthEnd)
            .ToListAsync(ct);

        var approvedLeaves = await _db.LeaveRequests
            .AsNoTracking()
            .Where(r =>
                r.CompanyId == companyId &&
                empIds.Contains(r.UserId) &&
                r.Status == RequestStatus.Approved &&
                (r.Type == LeaveType.AnnualLeave || r.Type == LeaveType.SickLeave || r.Type == LeaveType.UnpaidLeave) &&
                r.StartDate <= effectiveEnd &&
                r.EndDate >= monthStart)
            .ToListAsync(ct);

        var byEmployee = attendances.GroupBy(a => a.UserId).ToDictionary(g => g.Key, g => g.ToList());
        var leavesByEmployee = approvedLeaves.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => g.ToList());

        return employees.Select(emp =>
        {
            var records = byEmployee.TryGetValue(emp.Id, out var list) ? list : new List<Attendance>();
            var empLeaves = leavesByEmployee.TryGetValue(emp.Id, out var lList) ? lList : new List<LeaveRequest>();

            var coveredDates = records.Where(r => r.CheckInUtc.HasValue).Select(r => r.WorkDate).ToHashSet();
            foreach (var leave in empLeaves)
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

            var presentDays = records.Count(r => r.CheckInUtc.HasValue);
            var lateMinutes = records.Sum(r => r.LateMinutes);
            var workedMinutes = records.Sum(r => r.WorkedMinutes ?? 0);
            var missingCheckOut = records.Count(r => r.CheckInUtc.HasValue && !r.CheckOutUtc.HasValue && r.WorkDate < today);
            var absentDays = Math.Max(0, expectedWorkingDays - coveredDates.Count);

            return new EmployeeMonthlyReportDto(
                emp.Id,
                emp.FullName,
                emp.Email,
                emp.JobTitle,
                expectedWorkingDays,
                presentDays,
                absentDays,
                lateMinutes,
                workedMinutes,
                missingCheckOut);
        }).ToList();
    }

    public async Task<(byte[] Content, string FileName)> ExportMonthlyReportAsync(
        int year,
        int month,
        Guid? employeeId,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var settings = await GetSettingsEntityAsync(companyId, ct);
        var rows = await GetMonthlyReportAsync(year, month, employeeId, ct);
        var bytes = _excel.ExportMonthlyReport(year, month, settings.CompanyName, rows);
        return (bytes, $"hader-attendance-{year}-{month:D2}.xlsx");
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(
        Guid? actorId,
        string? action,
        string? entity,
        DateTime? fromUtc,
        DateTime? toUtc,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);

        var query = _db.AuditLogs
            .AsNoTracking()
            .Include(l => l.Actor)
            .Where(l => l.CompanyId == companyId);

        if (actorId.HasValue)
        {
            query = query.Where(l => l.ActorId == actorId.Value);
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            var act = action.Trim();
            query = query.Where(l => l.Action == act);
        }

        if (!string.IsNullOrWhiteSpace(entity))
        {
            var ent = entity.Trim();
            query = query.Where(l => l.Entity == ent);
        }

        if (fromUtc.HasValue)
        {
            query = query.Where(l => l.CreatedAtUtc >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            query = query.Where(l => l.CreatedAtUtc <= toUtc.Value);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(l => l.CreatedAtUtc)
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .Select(l => new AuditLogDto(
                l.Id,
                l.ActorId,
                l.Actor != null ? l.Actor.FullName : null,
                l.Action,
                l.Entity,
                l.EntityId,
                l.OldValue,
                l.NewValue,
                l.IpAddress,
                l.CreatedAtUtc))
            .ToListAsync(ct);

        return new PagedResult<AuditLogDto>(items, normPage, normSize, total);
    }

    private async Task<CompanySettings> GetSettingsEntityAsync(Guid companyId, CancellationToken ct)
    {
        return await _db.CompanySettings.AsNoTracking().FirstOrDefaultAsync(s => s.CompanyId == companyId, ct)
            ?? throw AppException.NotFound("Company settings have not been initialized.");
    }

    private async Task RevokeUserTokensAsync(Guid userId, DateTime now, CancellationToken ct)
    {
        var tokens = await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAtUtc == null)
            .ToListAsync(ct);

        foreach (var t in tokens)
        {
            t.RevokedAtUtc = now;
        }

        var webSessions = await _db.WebSessions
            .Where(s => s.UserId == userId && s.IsActive)
            .ToListAsync(ct);

        foreach (var ws in webSessions)
        {
            ws.IsActive = false;
            ws.RevokedAtUtc = now;
        }

        var challenges = await _db.AuthChallenges
            .Where(c => c.UserId == userId && c.UsedAtUtc == null && c.ExpiresAtUtc > now)
            .ToListAsync(ct);

        foreach (var c in challenges)
        {
            c.UsedAtUtc = now;
        }

        var pushTokens = await _db.PushTokens
            .Where(t => t.UserId == userId)
            .ToListAsync(ct);

        if (pushTokens.Count > 0)
        {
            _db.PushTokens.RemoveRange(pushTokens);
        }
    }

    private static EmployeeDetailDto MapEmployeeDetail(User user)
    {
        var activeDevice = user.Devices.FirstOrDefault(d => d.IsActive);
        return new EmployeeDetailDto(
            user.Id,
            user.FullName,
            user.Email,
            user.Phone,
            user.Role,
            user.JobTitle,
            user.IsActive,
            user.MustChangePassword,
            user.CreatedAtUtc,
            user.UpdatedAtUtc,
            activeDevice is null
                ? null
                : new EmployeeDeviceDto(activeDevice.Id, activeDevice.Platform, activeDevice.Model, activeDevice.RegisteredAtUtc));
    }

    private static CompanySettingsDto MapSettings(CompanySettings s)
    {
        return new CompanySettingsDto(
            s.CompanyName,
            s.OfficeLatitude,
            s.OfficeLongitude,
            s.AllowedRadiusMeters,
            s.MaxAccuracyMeters,
            s.WorkStartTime,
            s.WorkEndTime,
            s.LateGraceMinutes,
            s.GetWeekendDaySet().Select(d => (int)d).OrderBy(x => x).ToList(),
            s.TimeZoneId,
            s.UpdatedAtUtc,
            s.CorrectionMaxDaysBack);
    }

    private static AttendanceDetailDto MapAttendanceDetail(Attendance a, DateOnly today, User? userOverride = null)
    {
        var user = userOverride ?? a.User;
        return new AttendanceDetailDto(
            a.Id,
            a.UserId,
            user.FullName,
            user.Email,
            a.WorkDate,
            a.CheckInUtc,
            a.CheckOutUtc,
            a.CheckInLatitude,
            a.CheckInLongitude,
            a.CheckInAccuracyMeters,
            a.CheckInDistanceMeters,
            a.CheckOutLatitude,
            a.CheckOutLongitude,
            a.CheckOutAccuracyMeters,
            a.CheckOutDistanceMeters,
            a.LateMinutes,
            a.WorkedMinutes,
            a.IsManuallyEdited,
            a.ManualEditReason,
            a.LastEditedById,
            a.LastEditedAtUtc,
            a.CheckInUtc.HasValue && !a.CheckOutUtc.HasValue && a.WorkDate < today);
    }

    private static string GenerateReadableCode()
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        Span<byte> bytes = stackalloc byte[12];
        RandomNumberGenerator.Fill(bytes);
        Span<char> chars = stackalloc char[14];
        var pos = 0;
        for (var i = 0; i < 12; i++)
        {
            if (i > 0 && i % 4 == 0)
            {
                chars[pos++] = '-';
            }

            chars[pos++] = alphabet[bytes[i] % alphabet.Length];
        }

        return new string(chars);
    }
}
