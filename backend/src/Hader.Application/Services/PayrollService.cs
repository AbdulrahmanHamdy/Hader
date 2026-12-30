using System.Text.Json;
using System.Text.Json.Serialization;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Common;
using Hader.Domain.Entities;
using Hader.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Hader.Application.Services;

public sealed class PayrollService
{
    private static readonly JsonSerializerOptions SnapshotJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IHaderDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditLogger _audit;
    private readonly IExcelExportService _excel;

    public PayrollService(
        IHaderDbContext db,
        ITenantContext tenant,
        IDateTimeProvider clock,
        IAuditLogger audit,
        IExcelExportService excel)
    {
        _db = db;
        _tenant = tenant;
        _clock = clock;
        _audit = audit;
        _excel = excel;
    }

    public async Task<PayrollRuleDto> GetRulesAsync(CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var rule = await GetOrCreateRuleEntityAsync(companyId, ct);
        return MapRule(rule);
    }

    public async Task<PayrollRuleDto> UpdateRulesAsync(
        Guid adminId,
        UpdatePayrollRuleRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var rule = await GetOrCreateRuleEntityAsync(companyId, ct);

        var oldSnapshot = new
        {
            rule.DailyDivisor,
            rule.StandardDailyHours,
            rule.LateDeductionMode,
            rule.LateDeductionValue,
            rule.AbsenceDeductionFactor,
            rule.UnpaidLeaveDeductionFactor,
            rule.OvertimeThresholdMinutes,
            rule.OvertimeRateMultiplier
        };

        rule.DailyDivisor = request.DailyDivisor;
        rule.StandardDailyHours = request.StandardDailyHours;
        rule.LateDeductionMode = request.LateDeductionMode;
        rule.LateDeductionValue = request.LateDeductionValue;
        rule.AbsenceDeductionFactor = request.AbsenceDeductionFactor;
        rule.UnpaidLeaveDeductionFactor = request.UnpaidLeaveDeductionFactor;
        rule.OvertimeThresholdMinutes = request.OvertimeThresholdMinutes;
        rule.OvertimeRateMultiplier = request.OvertimeRateMultiplier;
        rule.UpdatedAtUtc = now;

        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            adminId,
            "PAYROLL_RULES_UPDATED",
            "PayrollRule",
            rule.Id.ToString(),
            oldSnapshot,
            new
            {
                rule.DailyDivisor,
                rule.StandardDailyHours,
                rule.LateDeductionMode,
                rule.LateDeductionValue,
                rule.AbsenceDeductionFactor,
                rule.UnpaidLeaveDeductionFactor,
                rule.OvertimeThresholdMinutes,
                rule.OvertimeRateMultiplier
            },
            ipAddress,
            ct,
            companyId);

        return MapRule(rule);
    }

    public async Task<PagedResult<SalaryProfileDto>> GetSalaryProfilesAsync(
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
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
        var profiles = await _db.SalaryProfiles
            .AsNoTracking()
            .Where(p => p.CompanyId == companyId && empIds.Contains(p.UserId))
            .ToDictionaryAsync(p => p.UserId, ct);

        var items = employees.Select(e =>
        {
            profiles.TryGetValue(e.Id, out var p);
            return new SalaryProfileDto(
                e.Id,
                e.FullName,
                e.Email,
                e.JobTitle,
                p?.BaseSalary ?? 0m,
                p?.Currency ?? "EGP",
                p?.EffectiveFrom,
                p?.UpdatedAtUtc);
        }).ToList();

        return new PagedResult<SalaryProfileDto>(items, normPage, normSize, total);
    }

    public async Task<SalaryProfileDto> SetSalaryProfileAsync(
        Guid adminId,
        Guid userId,
        SetSalaryProfileRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var employee = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.CompanyId == companyId && u.Id == userId && u.Role == UserRole.Employee, ct)
            ?? throw AppException.NotFound("Employee not found.");

        var profile = await _db.SalaryProfiles.FirstOrDefaultAsync(p => p.CompanyId == companyId && p.UserId == userId, ct);
        var currency = request.Currency.Trim().ToUpperInvariant();
        var oldMeta = profile is null ? null : new { profile.Currency, profile.EffectiveFrom };

        if (profile is null)
        {
            profile = new SalaryProfile
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                UserId = userId,
                BaseSalary = PayrollCalculator.RoundMoney(request.BaseSalary),
                Currency = currency,
                EffectiveFrom = request.EffectiveFrom,
                UpdatedAtUtc = now,
                Version = 1
            };
            _db.SalaryProfiles.Add(profile);
        }
        else
        {
            profile.BaseSalary = PayrollCalculator.RoundMoney(request.BaseSalary);
            profile.Currency = currency;
            profile.EffectiveFrom = request.EffectiveFrom;
            profile.UpdatedAtUtc = now;
            profile.Version++;
        }

        await SaveWithConcurrencyCheckAsync(ct);

        // Security: never log salary numbers in audit logs.
        await _audit.LogAsync(
            adminId,
            "SALARY_PROFILE_UPDATED",
            "SalaryProfile",
            profile.Id.ToString(),
            oldMeta,
            new { TargetUserId = userId, profile.Currency, profile.EffectiveFrom },
            ipAddress,
            ct,
            companyId);

        return new SalaryProfileDto(
            employee.Id,
            employee.FullName,
            employee.Email,
            employee.JobTitle,
            profile.BaseSalary,
            profile.Currency,
            profile.EffectiveFrom,
            profile.UpdatedAtUtc);
    }

    public async Task<PayrollRunDto?> GetRunAsync(int year, int month, CancellationToken ct)
    {
        ValidateYearMonth(year, month);
        var companyId = _tenant.RequireCompanyId();
        var run = await _db.PayrollRuns
            .AsNoTracking()
            .Include(r => r.Items)
            .ThenInclude(i => i.User)
            .FirstOrDefaultAsync(r => r.CompanyId == companyId && r.Year == year && r.Month == month, ct);

        return run is null ? null : MapRunDto(run);
    }

    public async Task<PayrollRunDto> GenerateDraftAsync(
        Guid adminId,
        int year,
        int month,
        string? ipAddress,
        CancellationToken ct)
    {
        ValidateYearMonth(year, month);
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var settings = await _db.CompanySettings.AsNoTracking().FirstOrDefaultAsync(s => s.CompanyId == companyId, ct)
            ?? throw AppException.NotFound("Company settings have not been initialized.");

        var rule = await GetOrCreateRuleEntityAsync(companyId, ct);
        var existingRun = await _db.PayrollRuns
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.CompanyId == companyId && r.Year == year && r.Month == month, ct);

        if (existingRun is not null && existingRun.Status == PayrollRunStatus.Locked)
        {
            throw AppException.Conflict(ErrorCodes.Conflict, "This payroll month is permanently locked and cannot be regenerated.");
        }

        var monthStart = new DateOnly(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var today = AttendanceTimeCalculator.GetWorkDate(now, settings.TimeZoneId);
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

        var employees = await _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId && u.Role == UserRole.Employee && u.IsActive)
            .OrderBy(u => u.FullName)
            .ToListAsync(ct);

        var empIds = employees.Select(e => e.Id).ToList();

        var salaries = await _db.SalaryProfiles
            .AsNoTracking()
            .Where(s => s.CompanyId == companyId && empIds.Contains(s.UserId))
            .ToDictionaryAsync(s => s.UserId, ct);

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

        var attByEmp = attendances.GroupBy(a => a.UserId).ToDictionary(g => g.Key, g => g.ToList());
        var leavesByEmp = approvedLeaves.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => g.ToList());

        var existingManualAdjustments = existingRun?.Items.ToDictionary(
            i => i.UserId,
            i => (i.ManualBonus, i.ManualDeduction, i.ManualAdjustmentReason))
            ?? new Dictionary<Guid, (decimal, decimal, string?)>();

        var snapshotDto = MapRule(rule);
        var snapshotJson = JsonSerializer.Serialize(snapshotDto, SnapshotJsonOptions);

        PayrollRun run;
        if (existingRun is null)
        {
            run = new PayrollRun
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                Year = year,
                Month = month,
                Status = PayrollRunStatus.Draft,
                RulesSnapshotJson = snapshotJson,
                GeneratedById = adminId,
                GeneratedAtUtc = now,
                Version = 1
            };
            _db.PayrollRuns.Add(run);
        }
        else
        {
            run = existingRun;
            run.RulesSnapshotJson = snapshotJson;
            run.GeneratedById = adminId;
            run.GeneratedAtUtc = now;
            run.Version++;
            _db.PayrollItems.RemoveRange(existingRun.Items);
            existingRun.Items.Clear();
        }

        var generatedItems = new List<PayrollItem>(employees.Count);
        foreach (var emp in employees)
        {
            salaries.TryGetValue(emp.Id, out var profile);
            var baseSalary = profile?.BaseSalary ?? 0m;
            var currency = profile?.Currency ?? "EGP";

            var empAtt = attByEmp.TryGetValue(emp.Id, out var al) ? al : new List<Attendance>();
            var empLeaves = leavesByEmp.TryGetValue(emp.Id, out var ll) ? ll : new List<LeaveRequest>();

            var coveredWorkingDates = empAtt
                .Where(a => a.CheckInUtc.HasValue && workingDaySet.Contains(a.WorkDate))
                .Select(a => a.WorkDate)
                .ToHashSet();

            decimal paidLeaveDays = 0m;
            decimal unpaidLeaveDays = 0m;

            foreach (var leave in empLeaves)
            {
                var start = leave.StartDate < monthStart ? monthStart : leave.StartDate;
                var end = leave.EndDate > effectiveEnd ? effectiveEnd : leave.EndDate;
                var daysInPeriod = 0;

                for (var d = start; d <= end; d = d.AddDays(1))
                {
                    if (workingDaySet.Contains(d))
                    {
                        coveredWorkingDates.Add(d);
                        daysInPeriod++;
                    }
                }

                if (leave.Type == LeaveType.UnpaidLeave)
                {
                    unpaidLeaveDays += daysInPeriod;
                }
                else
                {
                    paidLeaveDays += daysInPeriod;
                }
            }

            var presentDays = empAtt.Count(a => a.CheckInUtc.HasValue);
            var absentDays = Math.Max(0, expectedWorkingDays - coveredWorkingDates.Count);

            existingManualAdjustments.TryGetValue(emp.Id, out var prevAdj);

            var calc = PayrollCalculator.Calculate(new PayrollCalculationInput(
                baseSalary,
                expectedWorkingDays,
                presentDays,
                paidLeaveDays,
                unpaidLeaveDays,
                absentDays,
                empAtt.Select(a => (a.LateMinutes, a.WorkedMinutes)).ToList(),
                settings.LateGraceMinutes,
                rule,
                prevAdj.Item1,
                prevAdj.Item2));

            var item = new PayrollItem
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                PayrollRunId = run.Id,
                UserId = emp.Id,
                CurrencySnapshot = currency,
                BaseSalarySnapshot = PayrollCalculator.RoundMoney(baseSalary),
                ExpectedWorkingDays = expectedWorkingDays,
                PresentDays = presentDays,
                ApprovedPaidLeaveDays = paidLeaveDays,
                UnpaidLeaveDays = unpaidLeaveDays,
                AbsentDays = absentDays,
                EffectiveLateMinutes = calc.EffectiveLateMinutes,
                OvertimeMinutes = calc.OvertimeMinutes,
                LateDeduction = calc.LateDeduction,
                AbsenceDeduction = calc.AbsenceDeduction,
                UnpaidLeaveDeduction = calc.UnpaidLeaveDeduction,
                OvertimeAmount = calc.OvertimeAmount,
                ManualBonus = prevAdj.Item1,
                ManualDeduction = prevAdj.Item2,
                ManualAdjustmentReason = prevAdj.Item3,
                NetSalary = calc.NetSalary,
                Version = 1
            };

            _db.PayrollItems.Add(item);
            generatedItems.Add(item);
        }

        await SaveWithConcurrencyCheckAsync(ct);

        await _audit.LogAsync(
            adminId,
            "PAYROLL_DRAFT_GENERATED",
            "PayrollRun",
            run.Id.ToString(),
            null,
            new { Year = year, Month = month, EmployeeCount = generatedItems.Count },
            ipAddress,
            ct,
            companyId);

        var empLookup = employees.ToDictionary(e => e.Id);
        return MapRunDto(run, empLookup, generatedItems);
    }

    public async Task<PayrollItemDto> AdjustItemAsync(
        Guid adminId,
        Guid itemId,
        AdjustPayrollItemRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var item = await _db.PayrollItems
            .Include(i => i.PayrollRun)
            .Include(i => i.User)
            .FirstOrDefaultAsync(i => i.CompanyId == companyId && i.Id == itemId, ct)
            ?? throw AppException.NotFound("Payroll item not found.");

        if (item.PayrollRun.Status == PayrollRunStatus.Locked)
        {
            throw AppException.Conflict(ErrorCodes.Conflict, "Cannot adjust items in a locked payroll run.");
        }

        item.ManualBonus = PayrollCalculator.RoundMoney(request.ManualBonus);
        item.ManualDeduction = PayrollCalculator.RoundMoney(request.ManualDeduction);
        item.ManualAdjustmentReason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();

        var rawNet = item.BaseSalarySnapshot
            - item.LateDeduction
            - item.AbsenceDeduction
            - item.UnpaidLeaveDeduction
            - item.ManualDeduction
            + item.OvertimeAmount
            + item.ManualBonus;

        item.NetSalary = PayrollCalculator.RoundMoney(Math.Max(0m, rawNet));
        item.Version++;

        await SaveWithConcurrencyCheckAsync(ct);

        // Security: never log salary/bonus/deduction numeric values in logs.
        await _audit.LogAsync(
            adminId,
            "PAYROLL_ITEM_ADJUSTED",
            "PayrollItem",
            item.Id.ToString(),
            null,
            new
            {
                TargetUserId = item.UserId,
                HasBonus = item.ManualBonus > 0m,
                HasDeduction = item.ManualDeduction > 0m,
                item.ManualAdjustmentReason
            },
            ipAddress,
            ct,
            companyId);

        return MapItemDto(item, item.PayrollRun);
    }

    public async Task<PayrollRunDto> LockRunAsync(
        Guid adminId,
        int year,
        int month,
        string? ipAddress,
        CancellationToken ct)
    {
        ValidateYearMonth(year, month);
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;

        var run = await _db.PayrollRuns
            .Include(r => r.Items)
            .ThenInclude(i => i.User)
            .FirstOrDefaultAsync(r => r.CompanyId == companyId && r.Year == year && r.Month == month, ct)
            ?? throw AppException.NotFound("Payroll draft run not found for the requested month.");

        if (run.Status == PayrollRunStatus.Locked)
        {
            throw AppException.Conflict(ErrorCodes.ConcurrencyConflict, "Payroll run is already locked.");
        }

        run.Status = PayrollRunStatus.Locked;
        run.LockedById = adminId;
        run.LockedAtUtc = now;
        run.Version++;

        await SaveWithConcurrencyCheckAsync(ct);

        await _audit.LogAsync(
            adminId,
            "PAYROLL_RUN_LOCKED",
            "PayrollRun",
            run.Id.ToString(),
            new { Status = PayrollRunStatus.Draft },
            new { Status = PayrollRunStatus.Locked, Year = year, Month = month, ItemCount = run.Items.Count },
            ipAddress,
            ct,
            companyId);

        return MapRunDto(run);
    }

    public async Task<(byte[] Content, string FileName)> ExportRunAsync(
        int year,
        int month,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var run = await GetRunAsync(year, month, ct)
            ?? throw AppException.NotFound("Payroll run not found for the requested month.");

        var settings = await _db.CompanySettings.AsNoTracking().FirstOrDefaultAsync(s => s.CompanyId == companyId, ct);
        var companyName = settings?.CompanyName ?? "Hader";
        var bytes = _excel.ExportPayrollRun(year, month, companyName, run.Items);
        return (bytes, $"hader-payroll-{year}-{month:D2}.xlsx");
    }

    public async Task<IReadOnlyList<PayrollItemDto>> GetMyPayslipsAsync(Guid userId, CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var items = await _db.PayrollItems
            .AsNoTracking()
            .Include(i => i.PayrollRun)
            .Include(i => i.User)
            .Where(i => i.CompanyId == companyId && i.UserId == userId && i.PayrollRun.Status == PayrollRunStatus.Locked)
            .OrderByDescending(i => i.PayrollRun.Year)
            .ThenByDescending(i => i.PayrollRun.Month)
            .ToListAsync(ct);

        return items.Select(i => MapItemDto(i, i.PayrollRun)).ToList();
    }

    public async Task<PayrollItemDto> GetMyPayslipAsync(Guid userId, int year, int month, CancellationToken ct)
    {
        ValidateYearMonth(year, month);
        var companyId = _tenant.RequireCompanyId();
        var item = await _db.PayrollItems
            .AsNoTracking()
            .Include(i => i.PayrollRun)
            .Include(i => i.User)
            .FirstOrDefaultAsync(i =>
                i.CompanyId == companyId &&
                i.UserId == userId &&
                i.PayrollRun.Year == year &&
                i.PayrollRun.Month == month &&
                i.PayrollRun.Status == PayrollRunStatus.Locked, ct)
            ?? throw AppException.NotFound("Finalized payslip not found for this month.");

        return MapItemDto(item, item.PayrollRun);
    }

    private async Task<PayrollRule> GetOrCreateRuleEntityAsync(Guid companyId, CancellationToken ct)
    {
        var existing = await _db.PayrollRules.FirstOrDefaultAsync(r => r.CompanyId == companyId, ct);
        if (existing is not null)
        {
            return existing;
        }

        var nextId = (await _db.PayrollRules.MaxAsync(r => (int?)r.Id, ct) ?? 0) + 1;
        var rule = new PayrollRule
        {
            Id = nextId,
            CompanyId = companyId,
            DailyDivisor = 30.0000m,
            StandardDailyHours = 8.00m,
            LateDeductionMode = LateDeductionMode.PerMinuteProportional,
            LateDeductionValue = 1.0000m,
            AbsenceDeductionFactor = 1.0000m,
            UnpaidLeaveDeductionFactor = 1.0000m,
            OvertimeThresholdMinutes = 30,
            OvertimeRateMultiplier = 1.5000m,
            UpdatedAtUtc = _clock.UtcNow
        };
        _db.PayrollRules.Add(rule);
        await _db.SaveChangesAsync(ct);
        return rule;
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
                "The payroll record was modified concurrently. Please refresh and try again.");
        }
    }

    private static void ValidateYearMonth(int year, int month)
    {
        if (year < 2020 || year > 2100 || month < 1 || month > 12)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "Invalid year or month.");
        }
    }

    private static PayrollRuleDto MapRule(PayrollRule r) => new(
        r.DailyDivisor,
        r.StandardDailyHours,
        r.LateDeductionMode,
        r.LateDeductionValue,
        r.AbsenceDeductionFactor,
        r.UnpaidLeaveDeductionFactor,
        r.OvertimeThresholdMinutes,
        r.OvertimeRateMultiplier,
        r.UpdatedAtUtc);

    private static PayrollRunDto MapRunDto(
        PayrollRun run,
        IReadOnlyDictionary<Guid, User>? usersById = null,
        IReadOnlyCollection<PayrollItem>? overrideItems = null)
    {
        var snapshot = JsonSerializer.Deserialize<PayrollRuleDto>(run.RulesSnapshotJson, SnapshotJsonOptions)
            ?? new PayrollRuleDto(30m, 8m, LateDeductionMode.PerMinuteProportional, 1m, 1m, 1m, 30, 1.5m, run.GeneratedAtUtc);

        User? ResolveUser(PayrollItem i) =>
            i.User ?? (usersById is not null && usersById.TryGetValue(i.UserId, out var u) ? u : null);

        var sourceItems = overrideItems ?? (IReadOnlyCollection<PayrollItem>)run.Items;
        var items = sourceItems
            .OrderBy(i => ResolveUser(i)?.FullName ?? string.Empty)
            .Select(i => MapItemDto(i, run, ResolveUser(i)))
            .ToList();

        return new PayrollRunDto(
            run.Id,
            run.Year,
            run.Month,
            run.Status,
            snapshot,
            run.GeneratedAtUtc,
            run.LockedAtUtc,
            items);
    }

    private static PayrollItemDto MapItemDto(PayrollItem i, PayrollRun run, User? user = null)
    {
        var u = user ?? i.User;
        return new PayrollItemDto(
            i.Id,
            i.UserId,
            u?.FullName ?? string.Empty,
            u?.Email ?? string.Empty,
            u?.JobTitle,
            run.Year,
            run.Month,
            run.Status,
            i.CurrencySnapshot,
            i.BaseSalarySnapshot,
            i.ExpectedWorkingDays,
            i.PresentDays,
            i.ApprovedPaidLeaveDays,
            i.UnpaidLeaveDays,
            i.AbsentDays,
            i.EffectiveLateMinutes,
            i.OvertimeMinutes,
            i.LateDeduction,
            i.AbsenceDeduction,
            i.UnpaidLeaveDeduction,
            i.OvertimeAmount,
            i.ManualBonus,
            i.ManualDeduction,
            i.ManualAdjustmentReason,
            i.NetSalary);
    }
}
