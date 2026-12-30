using System.Security.Cryptography;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Common;
using Hader.Domain.Entities;
using Hader.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Hader.Application.Services;

public sealed class PlatformService
{
    private readonly IHaderDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly IPasswordService _passwords;
    private readonly IAuditLogger _audit;
    private readonly IRevocationCache _revocationCache;
    private readonly IEmailSender _emailSender;
    private readonly SmtpOptions _smtpOptions;
    private readonly FirebaseOptions _firebaseOptions;

    public PlatformService(
        IHaderDbContext db,
        IDateTimeProvider clock,
        IPasswordService passwords,
        IAuditLogger audit,
        IRevocationCache revocationCache,
        IEmailSender emailSender,
        IOptions<SmtpOptions> smtpOptions,
        IOptions<FirebaseOptions> firebaseOptions)
    {
        _db = db;
        _clock = clock;
        _passwords = passwords;
        _audit = audit;
        _revocationCache = revocationCache;
        _emailSender = emailSender;
        _smtpOptions = smtpOptions.Value;
        _firebaseOptions = firebaseOptions.Value;
    }

    public async Task<PlatformDashboardDto> GetDashboardAsync(CancellationToken ct)
    {
        var now = _clock.UtcNow;

        var companies = await _db.Companies
            .AsNoTracking()
            .Include(c => c.Settings)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(ct);

        var totalCompanies = companies.Count;
        var activeCompanies = companies.Count(c => c.Status == CompanyStatus.Active);
        var suspendedCompanies = companies.Count(c => c.Status == CompanyStatus.Suspended);
        var deactivatedCompanies = companies.Count(c => c.Status == CompanyStatus.Deactivated);

        var pendingRegs = await _db.CompanyRegistrationRequests
            .AsNoTracking()
            .CountAsync(r => r.Status == RegistrationRequestStatus.Pending, ct);

        var empCounts = await _db.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.Employee && u.CompanyId != null)
            .GroupBy(u => u.CompanyId!.Value)
            .Select(g => new
            {
                CompanyId = g.Key,
                Total = g.Count(),
                Active = g.Count(x => x.IsActive)
            })
            .ToDictionaryAsync(x => x.CompanyId, ct);

        var totalEmployees = empCounts.Values.Sum(x => x.Total);
        var activeEmployees = empCounts.Values.Sum(x => x.Active);

        // Determine each company's "today" in its configured timezone (usually Africa/Cairo),
        // then batch-load relevant attendance, holidays, and approved leaves cleanly.
        var companyWorkDates = companies.ToDictionary(
            c => c.Id,
            c => AttendanceTimeCalculator.GetWorkDate(now, c.Settings?.TimeZoneId ?? "Africa/Cairo"));

        var uniqueDates = companyWorkDates.Values.Distinct().ToList();
        var minDate = uniqueDates.Count > 0 ? uniqueDates.Min() : DateOnly.FromDateTime(now);
        var maxDate = uniqueDates.Count > 0 ? uniqueDates.Max() : DateOnly.FromDateTime(now);

        var todayAttendances = uniqueDates.Count == 0
            ? []
            : await _db.Attendances
                .AsNoTracking()
                .Where(a => a.WorkDate >= minDate && a.WorkDate <= maxDate && a.User.IsActive && a.User.Role == UserRole.Employee)
                .Select(a => new { a.CompanyId, a.UserId, a.WorkDate, a.CheckInUtc, a.LateMinutes })
                .ToListAsync(ct);

        var holidays = uniqueDates.Count == 0
            ? []
            : await _db.Holidays
                .AsNoTracking()
                .Where(h => h.Date >= minDate && h.Date <= maxDate)
                .Select(h => new { h.CompanyId, h.Date })
                .ToListAsync(ct);

        var leaves = uniqueDates.Count == 0
            ? []
            : await _db.LeaveRequests
                .AsNoTracking()
                .Where(r =>
                    r.Status == RequestStatus.Approved &&
                    (r.Type == LeaveType.AnnualLeave || r.Type == LeaveType.SickLeave || r.Type == LeaveType.UnpaidLeave) &&
                    r.StartDate <= maxDate &&
                    r.EndDate >= minDate &&
                    r.User.IsActive &&
                    r.User.Role == UserRole.Employee)
                .Select(r => new { r.CompanyId, r.UserId, r.StartDate, r.EndDate })
                .ToListAsync(ct);

        var lastActivities = await _db.AuditLogs
            .AsNoTracking()
            .Where(l => l.CompanyId != null)
            .GroupBy(l => l.CompanyId!.Value)
            .Select(g => new { CompanyId = g.Key, LastAt = g.Max(x => x.CreatedAtUtc) })
            .ToDictionaryAsync(x => x.CompanyId, x => x.LastAt, ct);

        int totalPresentToday = 0;
        int totalLateToday = 0;
        int totalAbsentToday = 0;

        var overview = new List<CompanyOverviewItemDto>(companies.Count);
        foreach (var company in companies)
        {
            var workDate = companyWorkDates[company.Id];
            var counts = empCounts.TryGetValue(company.Id, out var cCount) ? cCount : null;
            var cTotalEmp = counts?.Total ?? 0;
            var cActiveEmp = counts?.Active ?? 0;

            var compAtt = todayAttendances
                .Where(a => a.CompanyId == company.Id && a.WorkDate == workDate)
                .ToList();

            var present = compAtt.Count(a => a.CheckInUtc.HasValue);
            var late = compAtt.Count(a => a.LateMinutes > 0);

            var isHoliday = holidays.Any(h => h.CompanyId == company.Id && h.Date == workDate);
            var isWeekend = (company.Settings?.GetWeekendDaySet() ?? new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday })
                .Contains(workDate.DayOfWeek);

            int absent = 0;
            if (company.Status == CompanyStatus.Active && !isHoliday && !isWeekend && cActiveEmp > 0)
            {
                var leaveUsers = leaves
                    .Where(l => l.CompanyId == company.Id && l.StartDate <= workDate && l.EndDate >= workDate)
                    .Select(l => l.UserId);

                var covered = compAtt
                    .Where(a => a.CheckInUtc.HasValue)
                    .Select(a => a.UserId)
                    .Concat(leaveUsers)
                    .Distinct()
                    .Count();

                absent = Math.Max(0, cActiveEmp - covered);
            }

            if (company.Status == CompanyStatus.Active)
            {
                totalPresentToday += present;
                totalLateToday += late;
                totalAbsentToday += absent;
            }

            lastActivities.TryGetValue(company.Id, out var lastAt);
            overview.Add(new CompanyOverviewItemDto(
                company.Id,
                company.Name,
                company.Slug,
                company.Status,
                cTotalEmp,
                cActiveEmp,
                present,
                late,
                absent,
                lastAt == default ? null : lastAt));
        }

        var recentActivity = await QueryActivityLogs(companyId: null, action: null, entity: null, fromUtc: null, toUtc: null)
            .Take(12)
            .ToListAsync(ct);

        return new PlatformDashboardDto(
            totalCompanies,
            activeCompanies,
            suspendedCompanies,
            deactivatedCompanies,
            pendingRegs,
            totalEmployees,
            activeEmployees,
            totalPresentToday,
            totalAbsentToday,
            totalLateToday,
            recentActivity,
            overview.Take(10).ToList());
    }

    public async Task<PagedResult<PlatformCompanyListItemDto>> GetCompaniesAsync(
        CompanyStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);

        var query = _db.Companies
            .AsNoTracking()
            .Include(c => c.Settings)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(c =>
                c.Name.ToLower().Contains(term) ||
                c.Email.ToLower().Contains(term) ||
                c.Slug.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var companies = await query
            .OrderByDescending(c => c.CreatedAtUtc)
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .ToListAsync(ct);

        var companyIds = companies.Select(c => c.Id).ToList();

        var userStats = await _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId != null && companyIds.Contains(u.CompanyId.Value))
            .GroupBy(u => u.CompanyId!.Value)
            .Select(g => new
            {
                CompanyId = g.Key,
                AdminCount = g.Count(x => x.Role == UserRole.Admin),
                TotalEmployees = g.Count(x => x.Role == UserRole.Employee),
                ActiveEmployees = g.Count(x => x.Role == UserRole.Employee && x.IsActive)
            })
            .ToDictionaryAsync(x => x.CompanyId, ct);

        var datesByCompany = companies.ToDictionary(
            c => c.Id,
            c => AttendanceTimeCalculator.GetWorkDate(now, c.Settings?.TimeZoneId ?? "Africa/Cairo"));
        var minDate = datesByCompany.Count > 0 ? datesByCompany.Values.Min() : DateOnly.FromDateTime(now);
        var maxDate = datesByCompany.Count > 0 ? datesByCompany.Values.Max() : DateOnly.FromDateTime(now);

        var attRows = companyIds.Count == 0
            ? []
            : await _db.Attendances
                .AsNoTracking()
                .Where(a => companyIds.Contains(a.CompanyId) && a.WorkDate >= minDate && a.WorkDate <= maxDate && a.User.IsActive && a.User.Role == UserRole.Employee)
                .Select(a => new { a.CompanyId, a.WorkDate, a.CheckInUtc, a.LateMinutes })
                .ToListAsync(ct);

        var items = companies.Select(c =>
        {
            userStats.TryGetValue(c.Id, out var uStat);
            var wd = datesByCompany[c.Id];
            var att = attRows.Where(a => a.CompanyId == c.Id && a.WorkDate == wd).ToList();
            return new PlatformCompanyListItemDto(
                c.Id,
                c.Name,
                c.Slug,
                c.LegalName,
                c.Email,
                c.Phone,
                c.Industry,
                c.Status,
                uStat?.AdminCount ?? 0,
                uStat?.TotalEmployees ?? 0,
                uStat?.ActiveEmployees ?? 0,
                att.Count(a => a.CheckInUtc.HasValue),
                att.Count(a => a.LateMinutes > 0),
                c.ActivatedAtUtc,
                c.CreatedAtUtc);
        }).ToList();

        return new PagedResult<PlatformCompanyListItemDto>(items, normPage, normSize, total);
    }

    public async Task<PlatformCompanyDetailDto> GetCompanyDetailAsync(Guid companyId, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var company = await _db.Companies
            .AsNoTracking()
            .Include(c => c.Settings)
            .FirstOrDefaultAsync(c => c.Id == companyId, ct)
            ?? throw AppException.NotFound("Company not found.");

        var admins = await _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId && u.Role == UserRole.Admin)
            .OrderBy(u => u.AdminTier)
            .ThenBy(u => u.CreatedAtUtc)
            .Select(u => new PlatformAdminSummaryDto(
                u.Id,
                company.Id,
                company.Name,
                company.Status,
                u.FullName,
                u.Email,
                u.Phone,
                u.AdminTier,
                u.IsActive,
                u.MustChangePassword,
                u.Devices.Any(d => d.IsActive),
                u.CreatedAtUtc,
                u.UpdatedAtUtc))
            .ToListAsync(ct);

        var totalEmployees = await _db.Users
            .AsNoTracking()
            .CountAsync(u => u.CompanyId == companyId && u.Role == UserRole.Employee, ct);

        var activeEmployees = await _db.Users
            .AsNoTracking()
            .CountAsync(u => u.CompanyId == companyId && u.Role == UserRole.Employee && u.IsActive, ct);

        var tz = company.Settings?.TimeZoneId ?? "Africa/Cairo";
        var today = AttendanceTimeCalculator.GetWorkDate(now, tz);
        var fromDate = today.AddDays(-6);

        var recentAtt = await _db.Attendances
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId && a.WorkDate >= fromDate && a.WorkDate <= today && a.User.IsActive && a.User.Role == UserRole.Employee)
            .Select(a => new { a.UserId, a.WorkDate, a.CheckInUtc, a.CheckOutUtc, a.LateMinutes })
            .ToListAsync(ct);

        var holidays = (await _db.Holidays
            .AsNoTracking()
            .Where(h => h.CompanyId == companyId && h.Date >= fromDate && h.Date <= today)
            .Select(h => h.Date)
            .ToListAsync(ct))
            .ToHashSet();

        var leaves = await _db.LeaveRequests
            .AsNoTracking()
            .Where(r =>
                r.CompanyId == companyId &&
                r.Status == RequestStatus.Approved &&
                (r.Type == LeaveType.AnnualLeave || r.Type == LeaveType.SickLeave || r.Type == LeaveType.UnpaidLeave) &&
                r.StartDate <= today &&
                r.EndDate >= fromDate &&
                r.User.IsActive &&
                r.User.Role == UserRole.Employee)
            .Select(r => new { r.UserId, r.StartDate, r.EndDate })
            .ToListAsync(ct);

        var weekendSet = company.Settings?.GetWeekendDaySet() ?? new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday };

        var trend = new List<DailyAttendanceTrendPointDto>(7);
        for (var d = fromDate; d <= today; d = d.AddDays(1))
        {
            var dayAtt = recentAtt.Where(a => a.WorkDate == d).ToList();
            var p = dayAtt.Count(a => a.CheckInUtc.HasValue);
            var l = dayAtt.Count(a => a.LateMinutes > 0);
            var abs = 0;
            if (company.Status == CompanyStatus.Active && !holidays.Contains(d) && !weekendSet.Contains(d.DayOfWeek) && activeEmployees > 0)
            {
                var covered = dayAtt.Where(a => a.CheckInUtc.HasValue).Select(a => a.UserId)
                    .Concat(leaves.Where(lr => lr.StartDate <= d && lr.EndDate >= d).Select(lr => lr.UserId))
                    .Distinct()
                    .Count();
                abs = Math.Max(0, activeEmployees - covered);
            }
            trend.Add(new DailyAttendanceTrendPointDto(d, p, l, abs));
        }

        var todayPoint = trend[^1];
        var checkedOutToday = recentAtt.Count(a => a.WorkDate == today && a.CheckOutUtc.HasValue);

        var activity = await QueryActivityLogs(companyId, action: null, entity: null, fromUtc: null, toUtc: null)
            .Take(20)
            .ToListAsync(ct);

        return new PlatformCompanyDetailDto(
            company.Id,
            company.Name,
            company.Slug,
            company.LegalName,
            company.Email,
            company.Phone,
            company.Address,
            company.Industry,
            company.Status,
            company.SubscriptionPlanCode,
            company.SuspensionReason,
            company.ActivatedAtUtc,
            company.SuspendedAtUtc,
            company.CreatedAtUtc,
            company.UpdatedAtUtc,
            admins,
            totalEmployees,
            activeEmployees,
            todayPoint.PresentCount,
            todayPoint.LateCount,
            todayPoint.AbsentCount,
            checkedOutToday,
            trend,
            activity);
    }

    public async Task<CompanySummaryDto> UpdateCompanyProfileAsync(
        Guid superAdminId,
        Guid companyId,
        UpdateCompanyProfileRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var company = await _db.Companies
            .Include(c => c.Settings)
            .FirstOrDefaultAsync(c => c.Id == companyId, ct)
            ?? throw AppException.NotFound("Company not found.");

        var oldVal = new { company.Name, company.LegalName, company.Email, company.Phone, company.Address, company.Industry };

        company.Name = request.Name.Trim();
        company.LegalName = NormalizeOptional(request.LegalName);
        company.Email = request.Email.Trim().ToLowerInvariant();
        company.Phone = NormalizeOptional(request.Phone);
        company.Address = NormalizeOptional(request.Address);
        company.Industry = NormalizeOptional(request.Industry);
        company.UpdatedAtUtc = now;

        if (company.Settings is not null)
        {
            company.Settings.CompanyName = company.Name;
            company.Settings.UpdatedAtUtc = now;
        }

        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            superAdminId,
            "COMPANY_UPDATED",
            "Company",
            company.Id.ToString(),
            oldVal,
            new { company.Name, company.LegalName, company.Email, company.Phone, company.Address, company.Industry },
            ipAddress,
            ct,
            company.Id);

        return new CompanySummaryDto(
            company.Id,
            company.Name,
            company.Slug,
            company.LegalName,
            company.Email,
            company.Phone,
            company.Address,
            company.Industry,
            company.Status,
            company.ActivatedAtUtc,
            company.CreatedAtUtc);
    }

    public async Task<CompanySummaryDto> ChangeCompanyStatusAsync(
        Guid superAdminId,
        Guid companyId,
        CompanyStatus targetStatus,
        CompanyStatusChangeRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var company = await _db.Companies.FirstOrDefaultAsync(c => c.Id == companyId, ct)
            ?? throw AppException.NotFound("Company not found.");

        if (targetStatus == CompanyStatus.Active)
        {
            var admins = await _db.Users
                .AsNoTracking()
                .Where(u => u.CompanyId == companyId && u.Role == UserRole.Admin)
                .ToListAsync(ct);

            var hasTwoAdmins = admins.Count == 2
                && admins.Any(a => a.AdminTier == AdminTier.Primary)
                && admins.Any(a => a.AdminTier == AdminTier.Secondary);

            if (!hasTwoAdmins && !request.ConfirmLegacyRecovery)
            {
                throw AppException.Unprocessable(
                    ErrorCodes.AdminLimitReached,
                    "A company must have both Primary and Secondary administrator accounts provisioned before becoming Active.");
            }
        }
        else if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 3)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "A reason is required when suspending or deactivating a company.");
        }

        var oldStatus = company.Status;
        company.Status = targetStatus;
        company.UpdatedAtUtc = now;

        if (targetStatus == CompanyStatus.Active)
        {
            company.ActivatedAtUtc ??= now;
            company.SuspendedAtUtc = null;
            company.SuspensionReason = null;
        }
        else
        {
            company.SuspendedAtUtc = now;
            company.SuspensionReason = request.Reason?.Trim();
            await RevokeAllCompanySessionsAsync(companyId, now, ct);
        }

        await _db.SaveChangesAsync(ct);
        _revocationCache.InvalidateCompany(companyId);

        var actionName = targetStatus switch
        {
            CompanyStatus.Active => "COMPANY_ACTIVATED",
            CompanyStatus.Suspended => "COMPANY_SUSPENDED",
            CompanyStatus.Deactivated => "COMPANY_DEACTIVATED",
            _ => "COMPANY_STATUS_CHANGED"
        };

        await _audit.LogAsync(
            superAdminId,
            actionName,
            "Company",
            company.Id.ToString(),
            new { Status = oldStatus },
            new { Status = targetStatus, company.SuspensionReason, request.ConfirmLegacyRecovery },
            ipAddress,
            ct,
            company.Id);

        return new CompanySummaryDto(
            company.Id,
            company.Name,
            company.Slug,
            company.LegalName,
            company.Email,
            company.Phone,
            company.Address,
            company.Industry,
            company.Status,
            company.ActivatedAtUtc,
            company.CreatedAtUtc);
    }

    public async Task<PlatformAdminSummaryDto> ProvisionSecondaryAdminAsync(
        Guid superAdminId,
        Guid companyId,
        CompanyAdminProvisionInput input,
        string? ipAddress,
        CancellationToken ct)
    {
        var company = await _db.Companies.FirstOrDefaultAsync(c => c.Id == companyId, ct)
            ?? throw AppException.NotFound("Company not found.");

        var admins = await _db.Users
            .Where(u => u.CompanyId == companyId && u.Role == UserRole.Admin)
            .ToListAsync(ct);

        if (admins.Count >= 2 || admins.Any(a => a.AdminTier == AdminTier.Secondary))
        {
            throw AppException.Conflict(
                ErrorCodes.AdminLimitReached,
                "This company already has its maximum of 2 administrator accounts.");
        }

        var email = input.Email.Trim().ToLowerInvariant();
        if (await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == email, ct))
        {
            throw AppException.Conflict(ErrorCodes.EmailAlreadyInUse, "An account with this email already exists.");
        }

        var tempPwd = string.IsNullOrWhiteSpace(input.TemporaryPassword)
            ? GenerateStrongPassword()
            : input.TemporaryPassword;

        var now = _clock.UtcNow;
        var admin = new User
        {
            Id = Guid.NewGuid(),
            CompanyId = company.Id,
            FullName = input.FullName.Trim(),
            Email = email,
            Phone = NormalizeOptional(input.Phone),
            Role = UserRole.Admin,
            AdminTier = AdminTier.Secondary,
            JobTitle = "Secondary Administrator",
            IsActive = true,
            MustChangePassword = true,
            CreatedAtUtc = now
        };
        admin.PasswordHash = _passwords.HashPassword(admin, tempPwd);

        _db.Users.Add(admin);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            superAdminId,
            "COMPANY_SECONDARY_ADMIN_PROVISIONED",
            "User",
            admin.Id.ToString(),
            null,
            new { admin.Email, admin.AdminTier },
            ipAddress,
            ct,
            company.Id);

        return new PlatformAdminSummaryDto(
            admin.Id,
            company.Id,
            company.Name,
            company.Status,
            admin.FullName,
            admin.Email,
            admin.Phone,
            admin.AdminTier,
            admin.IsActive,
            admin.MustChangePassword,
            false,
            admin.CreatedAtUtc,
            admin.UpdatedAtUtc);
    }

    public async Task<PagedResult<PlatformAdminSummaryDto>> GetAdministratorsAsync(
        Guid? companyId,
        bool? isActive,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);

        var query = _db.Users
            .AsNoTracking()
            .Include(u => u.Company)
            .Where(u => u.Role == UserRole.Admin && u.CompanyId != null);

        if (companyId.HasValue)
        {
            query = query.Where(u => u.CompanyId == companyId.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term) ||
                u.Company!.Name.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(u => u.Company!.Name)
            .ThenBy(u => u.AdminTier)
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .Select(u => new PlatformAdminSummaryDto(
                u.Id,
                u.CompanyId!.Value,
                u.Company!.Name,
                u.Company.Status,
                u.FullName,
                u.Email,
                u.Phone,
                u.AdminTier,
                u.IsActive,
                u.MustChangePassword,
                u.Devices.Any(d => d.IsActive),
                u.CreatedAtUtc,
                u.UpdatedAtUtc))
            .ToListAsync(ct);

        return new PagedResult<PlatformAdminSummaryDto>(items, normPage, normSize, total);
    }

    public async Task<PlatformAdminSummaryDto> UpdateAdministratorAsync(
        Guid superAdminId,
        Guid adminUserId,
        UpdateCompanyAdminRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var admin = await _db.Users
            .Include(u => u.Company)
            .Include(u => u.Devices.Where(d => d.IsActive))
            .FirstOrDefaultAsync(u => u.Id == adminUserId && u.Role == UserRole.Admin && u.CompanyId != null, ct)
            ?? throw AppException.NotFound("Company administrator not found.");

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == normalizedEmail && u.Id != adminUserId, ct))
        {
            throw AppException.Conflict(ErrorCodes.EmailAlreadyInUse, "Another account already uses this email.");
        }

        var oldVal = new { admin.FullName, admin.Email, admin.Phone };
        admin.FullName = request.FullName.Trim();
        admin.Email = normalizedEmail;
        admin.Phone = NormalizeOptional(request.Phone);
        admin.UpdatedAtUtc = now;

        await _db.SaveChangesAsync(ct);
        _revocationCache.InvalidateUser(admin.Id);

        await _audit.LogAsync(
            superAdminId,
            "COMPANY_ADMIN_UPDATED",
            "User",
            admin.Id.ToString(),
            oldVal,
            new { admin.FullName, admin.Email, admin.Phone },
            ipAddress,
            ct,
            admin.CompanyId);

        return MapAdminSummary(admin);
    }

    public async Task<PlatformAdminSummaryDto> UpdateAdministratorStatusAsync(
        Guid superAdminId,
        Guid adminUserId,
        UpdateEmployeeStatusRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var admin = await _db.Users
            .Include(u => u.Company)
            .Include(u => u.Devices.Where(d => d.IsActive))
            .FirstOrDefaultAsync(u => u.Id == adminUserId && u.Role == UserRole.Admin && u.CompanyId != null, ct)
            ?? throw AppException.NotFound("Company administrator not found.");

        if (!request.IsActive)
        {
            var otherActiveAdmins = await _db.Users
                .AsNoTracking()
                .CountAsync(u => u.CompanyId == admin.CompanyId && u.Role == UserRole.Admin && u.Id != admin.Id && u.IsActive, ct);

            if (otherActiveAdmins == 0)
            {
                throw AppException.Unprocessable(
                    ErrorCodes.AdminLimitReached,
                    "Cannot deactivate the last active administrator of a company.");
            }
        }

        var oldActive = admin.IsActive;
        admin.IsActive = request.IsActive;
        admin.UpdatedAtUtc = now;

        if (!request.IsActive)
        {
            await RevokeUserSessionsAsync(admin.Id, now, ct);
        }

        await _db.SaveChangesAsync(ct);
        _revocationCache.InvalidateUser(admin.Id);

        await _audit.LogAsync(
            superAdminId,
            request.IsActive ? "COMPANY_ADMIN_ACTIVATED" : "COMPANY_ADMIN_DEACTIVATED",
            "User",
            admin.Id.ToString(),
            new { IsActive = oldActive },
            new { request.IsActive },
            ipAddress,
            ct,
            admin.CompanyId);

        return MapAdminSummary(admin);
    }

    public async Task<PlatformResetAdminPasswordResultDto> ResetAdministratorPasswordAsync(
        Guid superAdminId,
        Guid adminUserId,
        PlatformResetAdminPasswordRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var admin = await _db.Users
            .Include(u => u.Company)
            .FirstOrDefaultAsync(u => u.Id == adminUserId && u.Role == UserRole.Admin && u.CompanyId != null, ct)
            ?? throw AppException.NotFound("Company administrator not found.");

        var tempPwd = string.IsNullOrWhiteSpace(request.TemporaryPassword)
            ? GenerateStrongPassword()
            : request.TemporaryPassword;

        admin.PasswordHash = _passwords.HashPassword(admin, tempPwd);
        admin.MustChangePassword = true;
        admin.AccessFailedCount = 0;
        admin.LockoutEndUtc = null;
        admin.UpdatedAtUtc = now;

        await RevokeUserSessionsAsync(admin.Id, now, ct);
        await _db.SaveChangesAsync(ct);
        _revocationCache.InvalidateUser(admin.Id);

        await _audit.LogAsync(
            superAdminId,
            "COMPANY_ADMIN_PASSWORD_RESET",
            "User",
            admin.Id.ToString(),
            null,
            new { MustChangePassword = true },
            ipAddress,
            ct,
            admin.CompanyId);

        var body = $"""
            Hello {admin.FullName},

            Your Hader SaaS administrator password for "{admin.Company?.Name}" has been reset by the Platform Administrator.
            Email: {admin.Email}
            Temporary Password: {tempPwd}

            You will be required to choose a new password upon sign-in.
            """;

        var emailDelivered = await _emailSender.SendAsync(
            admin.Email,
            "Hader SaaS Administrator Password Reset",
            body,
            ct);

        return new PlatformResetAdminPasswordResultDto(admin.Id, admin.Email, tempPwd, emailDelivered);
    }

    public async Task ResetAdministratorDeviceAsync(
        Guid superAdminId,
        Guid adminUserId,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var admin = await _db.Users
            .Include(u => u.Devices.Where(d => d.IsActive))
            .FirstOrDefaultAsync(u => u.Id == adminUserId && u.Role == UserRole.Admin && u.CompanyId != null, ct)
            ?? throw AppException.NotFound("Company administrator not found.");

        var revokedIds = new List<Guid>();
        foreach (var d in admin.Devices.Where(d => d.IsActive))
        {
            d.IsActive = false;
            d.RevokedAtUtc = now;
            revokedIds.Add(d.Id);
        }

        await RevokeUserSessionsAsync(admin.Id, now, ct);
        await _db.SaveChangesAsync(ct);
        _revocationCache.InvalidateUser(admin.Id);

        await _audit.LogAsync(
            superAdminId,
            "COMPANY_ADMIN_DEVICE_RESET",
            "User",
            admin.Id.ToString(),
            null,
            new { RevokedDeviceIds = revokedIds },
            ipAddress,
            ct,
            admin.CompanyId);
    }

    public async Task<PagedResult<PlatformActivityItemDto>> GetAuditLogsAsync(
        Guid? companyId,
        Guid? actorId,
        string? action,
        string? entity,
        DateTime? fromUtc,
        DateTime? toUtc,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);
        var query = QueryActivityLogs(companyId, action, entity, fromUtc, toUtc, actorId);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .ToListAsync(ct);

        return new PagedResult<PlatformActivityItemDto>(items, normPage, normSize, total);
    }

    public async Task<PlatformAnalyticsDto> GetAnalyticsAsync(int days, CancellationToken ct)
    {
        var clampedDays = Math.Clamp(days, 7, 90);
        var now = _clock.UtcNow;
        var toDate = DateOnly.FromDateTime(now);
        var fromDate = toDate.AddDays(-(clampedDays - 1));

        var companies = await _db.Companies
            .AsNoTracking()
            .Include(c => c.Settings)
            .ToListAsync(ct);

        var activeIds = companies.Where(c => c.Status == CompanyStatus.Active).Select(c => c.Id).ToHashSet();

        var regCounts = await _db.CompanyRegistrationRequests
            .AsNoTracking()
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, ct);

        var activeEmpByCompany = await _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId != null && activeIds.Contains(u.CompanyId.Value) && u.Role == UserRole.Employee && u.IsActive)
            .GroupBy(u => u.CompanyId!.Value)
            .Select(g => new { CompanyId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CompanyId, x => x.Count, ct);

        var attendances = await _db.Attendances
            .AsNoTracking()
            .Where(a => activeIds.Contains(a.CompanyId) && a.WorkDate >= fromDate && a.WorkDate <= toDate && a.User.Role == UserRole.Employee && a.User.IsActive)
            .Select(a => new { a.CompanyId, a.UserId, a.WorkDate, a.CheckInUtc, a.LateMinutes })
            .ToListAsync(ct);

        var holidays = await _db.Holidays
            .AsNoTracking()
            .Where(h => activeIds.Contains(h.CompanyId) && h.Date >= fromDate && h.Date <= toDate)
            .Select(h => new { h.CompanyId, h.Date })
            .ToListAsync(ct);

        var leaves = await _db.LeaveRequests
            .AsNoTracking()
            .Where(r =>
                activeIds.Contains(r.CompanyId) &&
                r.Status == RequestStatus.Approved &&
                (r.Type == LeaveType.AnnualLeave || r.Type == LeaveType.SickLeave || r.Type == LeaveType.UnpaidLeave) &&
                r.StartDate <= toDate &&
                r.EndDate >= fromDate &&
                r.User.IsActive &&
                r.User.Role == UserRole.Employee)
            .Select(r => new { r.CompanyId, r.UserId, r.StartDate, r.EndDate })
            .ToListAsync(ct);

        var trend = new List<DailyAttendanceTrendPointDto>(clampedDays);
        for (var d = fromDate; d <= toDate; d = d.AddDays(1))
        {
            int p = 0, l = 0, abs = 0;
            foreach (var c in companies.Where(x => x.Status == CompanyStatus.Active))
            {
                var cActiveEmp = activeEmpByCompany.TryGetValue(c.Id, out var cnt) ? cnt : 0;
                var dayAtt = attendances.Where(a => a.CompanyId == c.Id && a.WorkDate == d).ToList();
                p += dayAtt.Count(a => a.CheckInUtc.HasValue);
                l += dayAtt.Count(a => a.LateMinutes > 0);

                var isHoliday = holidays.Any(h => h.CompanyId == c.Id && h.Date == d);
                var weekendSet = c.Settings?.GetWeekendDaySet() ?? new HashSet<DayOfWeek> { DayOfWeek.Friday, DayOfWeek.Saturday };
                if (!isHoliday && !weekendSet.Contains(d.DayOfWeek) && cActiveEmp > 0)
                {
                    var covered = dayAtt.Where(a => a.CheckInUtc.HasValue).Select(a => a.UserId)
                        .Concat(leaves.Where(lr => lr.CompanyId == c.Id && lr.StartDate <= d && lr.EndDate >= d).Select(lr => lr.UserId))
                        .Distinct()
                        .Count();
                    abs += Math.Max(0, cActiveEmp - covered);
                }
            }
            trend.Add(new DailyAttendanceTrendPointDto(d, p, l, abs));
        }

        var topCompanies = companies
            .Where(c => c.Status == CompanyStatus.Active)
            .Select(c =>
            {
                var empCount = activeEmpByCompany.TryGetValue(c.Id, out var cnt) ? cnt : 0;
                var cAtt = attendances.Where(a => a.CompanyId == c.Id).ToList();
                return new CompanyAttendanceRankDto(
                    c.Id,
                    c.Name,
                    empCount,
                    cAtt.Count(a => a.CheckInUtc.HasValue),
                    cAtt.Count(a => a.LateMinutes > 0));
            })
            .OrderByDescending(x => x.PresentDaysInRange)
            .ThenByDescending(x => x.ActiveEmployees)
            .Take(10)
            .ToList();

        return new PlatformAnalyticsDto(
            clampedDays,
            fromDate,
            toDate,
            companies.Count,
            companies.Count(c => c.Status == CompanyStatus.Active),
            companies.Count(c => c.Status == CompanyStatus.Suspended),
            companies.Count(c => c.Status == CompanyStatus.Deactivated),
            new RegistrationFunnelDto(
                regCounts.GetValueOrDefault(RegistrationRequestStatus.Pending),
                regCounts.GetValueOrDefault(RegistrationRequestStatus.Approved),
                regCounts.GetValueOrDefault(RegistrationRequestStatus.Rejected)),
            trend,
            topCompanies);
    }

    public async Task<PlatformSettingsOverviewDto> GetPlatformSettingsOverviewAsync(string environmentName, CancellationToken ct)
    {
        var totalCompanies = await _db.Companies.AsNoTracking().CountAsync(ct);
        var totalPlatformAdmins = await _db.Users.AsNoTracking().CountAsync(u => u.Role == UserRole.PlatformSuperAdmin && u.IsActive, ct);

        return new PlatformSettingsOverviewDto(
            DatabaseHealthy: true,
            EnvironmentName: environmentName,
            SmtpConfigured: !string.IsNullOrWhiteSpace(_smtpOptions.Host) && !string.IsNullOrWhiteSpace(_smtpOptions.FromEmail),
            PushConfigured: !string.IsNullOrWhiteSpace(_firebaseOptions.ProjectId) || !string.IsNullOrWhiteSpace(_firebaseOptions.ServiceAccountPath),
            WebPortalUrl: string.IsNullOrWhiteSpace(_smtpOptions.WebPortalUrl) ? null : _smtpOptions.WebPortalUrl,
            TotalCompanies: totalCompanies,
            TotalPlatformAdmins: totalPlatformAdmins);
    }

    private IQueryable<PlatformActivityItemDto> QueryActivityLogs(
        Guid? companyId,
        string? action,
        string? entity,
        DateTime? fromUtc,
        DateTime? toUtc,
        Guid? actorId = null)
    {
        var query = _db.AuditLogs
            .AsNoTracking()
            .Include(l => l.Actor)
            .Include(l => l.Company)
            .AsQueryable();

        if (companyId.HasValue)
        {
            query = query.Where(l => l.CompanyId == companyId.Value);
        }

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

        return query
            .OrderByDescending(l => l.CreatedAtUtc)
            .Select(l => new PlatformActivityItemDto(
                l.Id,
                l.CompanyId,
                l.Company != null ? l.Company.Name : null,
                l.ActorId,
                l.Actor != null ? l.Actor.FullName : null,
                l.Action,
                l.Entity,
                l.EntityId,
                l.OldValue,
                l.NewValue,
                l.IpAddress,
                l.CreatedAtUtc));
    }

    private async Task RevokeAllCompanySessionsAsync(Guid companyId, DateTime now, CancellationToken ct)
    {
        var tokens = await _db.RefreshTokens
            .Where(t => t.CompanyId == companyId && t.RevokedAtUtc == null)
            .ToListAsync(ct);

        foreach (var t in tokens)
        {
            t.RevokedAtUtc = now;
        }

        var webSessions = await _db.WebSessions
            .Where(s => s.CompanyId == companyId && s.IsActive)
            .ToListAsync(ct);

        foreach (var ws in webSessions)
        {
            ws.IsActive = false;
            ws.RevokedAtUtc = now;
        }
    }

    private async Task RevokeUserSessionsAsync(Guid userId, DateTime now, CancellationToken ct)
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
    }

    private static PlatformAdminSummaryDto MapAdminSummary(User u) => new(
        u.Id,
        u.CompanyId!.Value,
        u.Company?.Name ?? string.Empty,
        u.Company?.Status ?? CompanyStatus.Active,
        u.FullName,
        u.Email,
        u.Phone,
        u.AdminTier,
        u.IsActive,
        u.MustChangePassword,
        u.Devices.Any(d => d.IsActive),
        u.CreatedAtUtc,
        u.UpdatedAtUtc);

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string GenerateStrongPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string special = "!@#$%^&*";
        const string all = upper + lower + digits + special;

        var chars = new char[14];
        chars[0] = upper[RandomNumberGenerator.GetInt32(upper.Length)];
        chars[1] = lower[RandomNumberGenerator.GetInt32(lower.Length)];
        chars[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        chars[3] = special[RandomNumberGenerator.GetInt32(special.Length)];

        for (var i = 4; i < chars.Length; i++)
        {
            chars[i] = all[RandomNumberGenerator.GetInt32(all.Length)];
        }

        for (var i = chars.Length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars);
    }
}
