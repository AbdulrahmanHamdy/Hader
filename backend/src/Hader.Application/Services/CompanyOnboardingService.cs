using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Common;
using Hader.Domain.Entities;
using Hader.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hader.Application.Services;

public sealed partial class CompanyOnboardingService
{
    private readonly IHaderDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly IPasswordService _passwords;
    private readonly IAuditLogger _audit;
    private readonly IEmailSender _emailSender;
    private readonly SmtpOptions _smtpOptions;
    private readonly ILogger<CompanyOnboardingService> _logger;

    public CompanyOnboardingService(
        IHaderDbContext db,
        IDateTimeProvider clock,
        IPasswordService passwords,
        IAuditLogger audit,
        IEmailSender emailSender,
        IOptions<SmtpOptions> smtpOptions,
        ILogger<CompanyOnboardingService> logger)
    {
        _db = db;
        _clock = clock;
        _passwords = passwords;
        _audit = audit;
        _emailSender = emailSender;
        _smtpOptions = smtpOptions.Value;
        _logger = logger;
    }

    public async Task<PublicCompanyRegistrationReceiptDto> SubmitPublicRegistrationAsync(
        PublicCompanyRegistrationRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var companyName = request.CompanyName.Trim();
        var companyEmail = NormalizeEmail(request.CompanyEmail);
        var primaryEmail = NormalizeEmail(request.PrimaryAdminEmail);
        var secondaryEmail = NormalizeEmail(request.SecondaryAdminEmail);

        if (primaryEmail == secondaryEmail)
        {
            throw AppException.BadRequest(
                ErrorCodes.ValidationError,
                "Primary and secondary administrators must have distinct email addresses.");
        }

        await EnsureAdminEmailsAvailableAsync(primaryEmail, secondaryEmail, ct);

        var duplicatePending = await _db.CompanyRegistrationRequests
            .AsNoTracking()
            .AnyAsync(r =>
                r.Status == RegistrationRequestStatus.Pending &&
                (r.CompanyEmail == companyEmail ||
                 r.CompanyName.ToLower() == companyName.ToLower() ||
                 r.PrimaryAdminEmail == primaryEmail ||
                 r.SecondaryAdminEmail == primaryEmail ||
                 r.PrimaryAdminEmail == secondaryEmail ||
                 r.SecondaryAdminEmail == secondaryEmail), ct);

        if (duplicatePending)
        {
            throw AppException.Conflict(
                ErrorCodes.DuplicateRegistrationRequest,
                "A pending company registration request already exists for this company or administrator email.");
        }

        var entity = new CompanyRegistrationRequest
        {
            Id = Guid.NewGuid(),
            CompanyName = companyName,
            LegalName = NormalizeOptional(request.LegalName),
            CompanyEmail = companyEmail,
            CompanyPhone = NormalizeOptional(request.CompanyPhone),
            Address = NormalizeOptional(request.Address),
            Industry = NormalizeOptional(request.Industry),
            Notes = NormalizeOptional(request.Notes),
            PrimaryAdminName = request.PrimaryAdminName.Trim(),
            PrimaryAdminEmail = primaryEmail,
            PrimaryAdminPhone = NormalizeOptional(request.PrimaryAdminPhone),
            SecondaryAdminName = request.SecondaryAdminName.Trim(),
            SecondaryAdminEmail = secondaryEmail,
            SecondaryAdminPhone = NormalizeOptional(request.SecondaryAdminPhone),
            Status = RegistrationRequestStatus.Pending,
            CreatedAtUtc = now,
            Version = 1
        };

        _db.CompanyRegistrationRequests.Add(entity);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            actorId: null,
            action: "COMPANY_REGISTRATION_SUBMITTED",
            entity: "CompanyRegistrationRequest",
            entityId: entity.Id.ToString(),
            oldValue: null,
            newValue: new { entity.CompanyName, entity.CompanyEmail, entity.PrimaryAdminEmail, entity.SecondaryAdminEmail },
            ipAddress: ipAddress,
            cancellationToken: ct,
            companyId: null);

        return new PublicCompanyRegistrationReceiptDto(
            entity.Id,
            entity.CompanyName,
            entity.Status,
            entity.CreatedAtUtc);
    }

    public async Task<PagedResult<CompanyRegistrationRequestDto>> GetRegistrationRequestsAsync(
        RegistrationRequestStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);
        var query = _db.CompanyRegistrationRequests.AsNoTracking().AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(r =>
                r.CompanyName.ToLower().Contains(term) ||
                r.CompanyEmail.ToLower().Contains(term) ||
                r.PrimaryAdminEmail.ToLower().Contains(term) ||
                r.SecondaryAdminEmail.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(r => r.Status == RegistrationRequestStatus.Pending ? 0 : 1)
            .ThenByDescending(r => r.CreatedAtUtc)
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .Select(r => new CompanyRegistrationRequestDto(
                r.Id,
                r.CompanyName,
                r.LegalName,
                r.CompanyEmail,
                r.CompanyPhone,
                r.Address,
                r.Industry,
                r.Notes,
                r.PrimaryAdminName,
                r.PrimaryAdminEmail,
                r.PrimaryAdminPhone,
                r.SecondaryAdminName,
                r.SecondaryAdminEmail,
                r.SecondaryAdminPhone,
                r.Status,
                r.ReviewedById,
                r.ReviewedAtUtc,
                r.RejectionReason,
                r.ApprovedCompanyId,
                r.CreatedAtUtc))
            .ToListAsync(ct);

        return new PagedResult<CompanyRegistrationRequestDto>(items, normPage, normSize, total);
    }

    public async Task<CompanyRegistrationRequestDto> GetRegistrationRequestByIdAsync(Guid id, CancellationToken ct)
    {
        var r = await _db.CompanyRegistrationRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw AppException.NotFound("Company registration request not found.");

        return MapRequestDto(r);
    }

    public async Task<CompanyProvisionResultDto> ManualCreateCompanyAsync(
        Guid superAdminId,
        ManualCreateCompanyRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var primaryEmail = NormalizeEmail(request.PrimaryAdmin.Email);
        var secondaryEmail = NormalizeEmail(request.SecondaryAdmin.Email);
        if (primaryEmail == secondaryEmail)
        {
            throw AppException.BadRequest(
                ErrorCodes.ValidationError,
                "Primary and secondary administrators must have distinct email addresses.");
        }

        var primaryTempPwd = string.IsNullOrWhiteSpace(request.PrimaryAdmin.TemporaryPassword)
            ? GenerateStrongTemporaryPassword()
            : request.PrimaryAdmin.TemporaryPassword;
        var secondaryTempPwd = string.IsNullOrWhiteSpace(request.SecondaryAdmin.TemporaryPassword)
            ? GenerateStrongTemporaryPassword()
            : request.SecondaryAdmin.TemporaryPassword;

        Company? createdCompany = null;
        User? primaryAdmin = null;
        User? secondaryAdmin = null;

        await _db.ExecuteInTransactionAsync(async token =>
        {
            await EnsureAdminEmailsAvailableAsync(primaryEmail, secondaryEmail, token);

            var now = _clock.UtcNow;
            createdCompany = await CreateCompanyWithDefaultsAndAdminsAsync(
                companyName: request.CompanyName.Trim(),
                legalName: NormalizeOptional(request.LegalName),
                companyEmail: NormalizeEmail(request.CompanyEmail),
                companyPhone: NormalizeOptional(request.CompanyPhone),
                address: NormalizeOptional(request.Address),
                industry: NormalizeOptional(request.Industry),
                timeZoneId: request.TimeZoneId.Trim(),
                createdByPlatformAdminId: superAdminId,
                primaryInput: new CompanyAdminProvisionInput(
                    request.PrimaryAdmin.FullName.Trim(),
                    primaryEmail,
                    NormalizeOptional(request.PrimaryAdmin.Phone),
                    primaryTempPwd),
                secondaryInput: new CompanyAdminProvisionInput(
                    request.SecondaryAdmin.FullName.Trim(),
                    secondaryEmail,
                    NormalizeOptional(request.SecondaryAdmin.Phone),
                    secondaryTempPwd),
                now: now,
                ct: token);

            primaryAdmin = createdCompany.Users.First(u => u.AdminTier == AdminTier.Primary);
            secondaryAdmin = createdCompany.Users.First(u => u.AdminTier == AdminTier.Secondary);

            await _db.SaveChangesAsync(token);
        }, ct);

        await _audit.LogAsync(
            actorId: superAdminId,
            action: "COMPANY_CREATED",
            entity: "Company",
            entityId: createdCompany!.Id.ToString(),
            oldValue: null,
            newValue: new
            {
                createdCompany.Name,
                createdCompany.Email,
                createdCompany.Status,
                PrimaryAdminEmail = primaryAdmin!.Email,
                SecondaryAdminEmail = secondaryAdmin!.Email
            },
            ipAddress: ipAddress,
            cancellationToken: ct,
            companyId: createdCompany.Id);

        var primarySent = await SendInviteBestEffortAsync(createdCompany, primaryAdmin, primaryTempPwd, ct);
        var secondarySent = await SendInviteBestEffortAsync(createdCompany, secondaryAdmin, secondaryTempPwd, ct);

        return new CompanyProvisionResultDto(
            MapCompanySummary(createdCompany),
            new ProvisionedAdminCredentialDto(
                primaryAdmin.Id, primaryAdmin.FullName, primaryAdmin.Email, AdminTier.Primary, primaryTempPwd, primarySent),
            new ProvisionedAdminCredentialDto(
                secondaryAdmin.Id, secondaryAdmin.FullName, secondaryAdmin.Email, AdminTier.Secondary, secondaryTempPwd, secondarySent));
    }

    public async Task<CompanyProvisionResultDto> ApproveRegistrationAsync(
        Guid superAdminId,
        Guid requestId,
        ApproveRegistrationRequest request,
        string? ipAddress,
        CancellationToken ct)
    {
        var primaryTempPwd = string.IsNullOrWhiteSpace(request.PrimaryAdminTemporaryPassword)
            ? GenerateStrongTemporaryPassword()
            : request.PrimaryAdminTemporaryPassword;
        var secondaryTempPwd = string.IsNullOrWhiteSpace(request.SecondaryAdminTemporaryPassword)
            ? GenerateStrongTemporaryPassword()
            : request.SecondaryAdminTemporaryPassword;

        Company? createdCompany = null;
        User? primaryAdmin = null;
        User? secondaryAdmin = null;
        CompanyRegistrationRequest? regEntity = null;

        try
        {
            await _db.ExecuteInTransactionAsync(async token =>
            {
                regEntity = await _db.CompanyRegistrationRequests
                    .FirstOrDefaultAsync(r => r.Id == requestId, token)
                    ?? throw AppException.NotFound("Company registration request not found.");

                if (regEntity.Status != RegistrationRequestStatus.Pending)
                {
                    throw AppException.Conflict(
                        ErrorCodes.ConcurrencyConflict,
                        "This company registration request has already been processed.");
                }

                await EnsureAdminEmailsAvailableAsync(regEntity.PrimaryAdminEmail, regEntity.SecondaryAdminEmail, token);

                var now = _clock.UtcNow;
                createdCompany = await CreateCompanyWithDefaultsAndAdminsAsync(
                    companyName: regEntity.CompanyName,
                    legalName: regEntity.LegalName,
                    companyEmail: regEntity.CompanyEmail,
                    companyPhone: regEntity.CompanyPhone,
                    address: regEntity.Address,
                    industry: regEntity.Industry,
                    timeZoneId: request.TimeZoneId.Trim(),
                    createdByPlatformAdminId: superAdminId,
                    primaryInput: new CompanyAdminProvisionInput(
                        regEntity.PrimaryAdminName,
                        regEntity.PrimaryAdminEmail,
                        regEntity.PrimaryAdminPhone,
                        primaryTempPwd),
                    secondaryInput: new CompanyAdminProvisionInput(
                        regEntity.SecondaryAdminName,
                        regEntity.SecondaryAdminEmail,
                        regEntity.SecondaryAdminPhone,
                        secondaryTempPwd),
                    now: now,
                    ct: token);

                primaryAdmin = createdCompany.Users.First(u => u.AdminTier == AdminTier.Primary);
                secondaryAdmin = createdCompany.Users.First(u => u.AdminTier == AdminTier.Secondary);

                regEntity.Status = RegistrationRequestStatus.Approved;
                regEntity.ReviewedById = superAdminId;
                regEntity.ReviewedAtUtc = now;
                regEntity.ApprovedCompanyId = createdCompany.Id;
                regEntity.Version++;

                await _db.SaveChangesAsync(token);
            }, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw AppException.Conflict(
                ErrorCodes.ConcurrencyConflict,
                "This company registration request was processed concurrently.");
        }

        await _audit.LogAsync(
            actorId: superAdminId,
            action: "COMPANY_REGISTRATION_APPROVED",
            entity: "CompanyRegistrationRequest",
            entityId: regEntity!.Id.ToString(),
            oldValue: new { Status = RegistrationRequestStatus.Pending },
            newValue: new
            {
                Status = RegistrationRequestStatus.Approved,
                ApprovedCompanyId = createdCompany!.Id,
                PrimaryAdminEmail = primaryAdmin!.Email,
                SecondaryAdminEmail = secondaryAdmin!.Email
            },
            ipAddress: ipAddress,
            cancellationToken: ct,
            companyId: createdCompany.Id);

        var primarySent = await SendInviteBestEffortAsync(createdCompany, primaryAdmin, primaryTempPwd, ct);
        var secondarySent = await SendInviteBestEffortAsync(createdCompany, secondaryAdmin, secondaryTempPwd, ct);

        return new CompanyProvisionResultDto(
            MapCompanySummary(createdCompany),
            new ProvisionedAdminCredentialDto(
                primaryAdmin.Id, primaryAdmin.FullName, primaryAdmin.Email, AdminTier.Primary, primaryTempPwd, primarySent),
            new ProvisionedAdminCredentialDto(
                secondaryAdmin.Id, secondaryAdmin.FullName, secondaryAdmin.Email, AdminTier.Secondary, secondaryTempPwd, secondarySent));
    }

    public async Task<CompanyRegistrationRequestDto> RejectRegistrationAsync(
        Guid superAdminId,
        Guid requestId,
        string reason,
        string? ipAddress,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var entity = await _db.CompanyRegistrationRequests
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw AppException.NotFound("Company registration request not found.");

        if (entity.Status != RegistrationRequestStatus.Pending)
        {
            throw AppException.Conflict(
                ErrorCodes.ConcurrencyConflict,
                "This company registration request has already been processed.");
        }

        entity.Status = RegistrationRequestStatus.Rejected;
        entity.ReviewedById = superAdminId;
        entity.ReviewedAtUtc = now;
        entity.RejectionReason = reason.Trim();
        entity.Version++;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw AppException.Conflict(
                ErrorCodes.ConcurrencyConflict,
                "This company registration request was processed concurrently.");
        }

        await _audit.LogAsync(
            actorId: superAdminId,
            action: "COMPANY_REGISTRATION_REJECTED",
            entity: "CompanyRegistrationRequest",
            entityId: entity.Id.ToString(),
            oldValue: new { Status = RegistrationRequestStatus.Pending },
            newValue: new { Status = RegistrationRequestStatus.Rejected, entity.RejectionReason },
            ipAddress: ipAddress,
            cancellationToken: ct,
            companyId: null);

        await SendRejectionBestEffortAsync(entity, ct);

        return MapRequestDto(entity);
    }

    private async Task<Company> CreateCompanyWithDefaultsAndAdminsAsync(
        string companyName,
        string? legalName,
        string companyEmail,
        string? companyPhone,
        string? address,
        string? industry,
        string timeZoneId,
        Guid createdByPlatformAdminId,
        CompanyAdminProvisionInput primaryInput,
        CompanyAdminProvisionInput secondaryInput,
        DateTime now,
        CancellationToken ct)
    {
        var slug = await GenerateUniqueSlugAsync(companyName, ct);
        var company = new Company
        {
            Id = Guid.NewGuid(),
            Name = companyName,
            Slug = slug,
            LegalName = legalName,
            Email = companyEmail,
            Phone = companyPhone,
            Address = address,
            Industry = industry,
            Status = CompanyStatus.Active,
            ActivatedAtUtc = now,
            CreatedByPlatformAdminId = createdByPlatformAdminId,
            CreatedAtUtc = now,
            Version = 1
        };

        var nextSettingsId = (await _db.CompanySettings.MaxAsync(s => (int?)s.Id, ct) ?? 0) + 1;
        var settings = new CompanySettings
        {
            Id = nextSettingsId,
            CompanyId = company.Id,
            CompanyName = companyName,
            OfficeLatitude = 30.044420m,
            OfficeLongitude = 31.235712m,
            AllowedRadiusMeters = 100,
            MaxAccuracyMeters = 50,
            WorkStartTime = new TimeOnly(9, 0),
            WorkEndTime = new TimeOnly(17, 0),
            LateGraceMinutes = 15,
            WeekendDays = "5,6",
            TimeZoneId = timeZoneId,
            CorrectionMaxDaysBack = 7,
            UpdatedAtUtc = now
        };

        var nextRuleId = (await _db.PayrollRules.MaxAsync(r => (int?)r.Id, ct) ?? 0) + 1;
        var payrollRule = new PayrollRule
        {
            Id = nextRuleId,
            CompanyId = company.Id,
            DailyDivisor = 30.0000m,
            StandardDailyHours = 8.00m,
            LateDeductionMode = LateDeductionMode.PerMinuteProportional,
            LateDeductionValue = 1.0000m,
            AbsenceDeductionFactor = 1.0000m,
            UnpaidLeaveDeductionFactor = 1.0000m,
            OvertimeThresholdMinutes = 30,
            OvertimeRateMultiplier = 1.5000m,
            UpdatedAtUtc = now
        };

        var primaryAdmin = new User
        {
            Id = Guid.NewGuid(),
            CompanyId = company.Id,
            FullName = primaryInput.FullName,
            Email = primaryInput.Email,
            Phone = primaryInput.Phone,
            Role = UserRole.Admin,
            AdminTier = AdminTier.Primary,
            JobTitle = "Primary Administrator",
            IsActive = true,
            MustChangePassword = true,
            CreatedAtUtc = now
        };
        primaryAdmin.PasswordHash = _passwords.HashPassword(primaryAdmin, primaryInput.TemporaryPassword!);

        var secondaryAdmin = new User
        {
            Id = Guid.NewGuid(),
            CompanyId = company.Id,
            FullName = secondaryInput.FullName,
            Email = secondaryInput.Email,
            Phone = secondaryInput.Phone,
            Role = UserRole.Admin,
            AdminTier = AdminTier.Secondary,
            JobTitle = "Secondary Administrator",
            IsActive = true,
            MustChangePassword = true,
            CreatedAtUtc = now
        };
        secondaryAdmin.PasswordHash = _passwords.HashPassword(secondaryAdmin, secondaryInput.TemporaryPassword!);

        company.Users.Add(primaryAdmin);
        company.Users.Add(secondaryAdmin);
        company.Settings = settings;
        company.PayrollRule = payrollRule;

        _db.Companies.Add(company);
        _db.CompanySettings.Add(settings);
        _db.PayrollRules.Add(payrollRule);
        _db.Users.AddRange(primaryAdmin, secondaryAdmin);

        return company;
    }

    private async Task EnsureAdminEmailsAvailableAsync(string primaryEmail, string secondaryEmail, CancellationToken ct)
    {
        var collision = await _db.Users
            .IgnoreQueryFilters()
            .Where(u => u.Email == primaryEmail || u.Email == secondaryEmail)
            .Select(u => u.Email)
            .FirstOrDefaultAsync(ct);

        if (collision is not null)
        {
            throw AppException.Conflict(
                ErrorCodes.EmailAlreadyInUse,
                $"The administrator email '{collision}' is already registered in the platform.");
        }
    }

    private async Task<string> GenerateUniqueSlugAsync(string companyName, CancellationToken ct)
    {
        var baseSlug = SlugRegex().Replace(companyName.Trim().ToLowerInvariant(), "-").Trim('-');
        if (string.IsNullOrWhiteSpace(baseSlug))
        {
            baseSlug = "company";
        }

        if (baseSlug.Length > 120)
        {
            baseSlug = baseSlug[..120];
        }

        var candidate = baseSlug;
        var suffix = 2;
        while (await _db.Companies.AsNoTracking().AnyAsync(c => c.Slug == candidate, ct))
        {
            candidate = $"{baseSlug}-{suffix++}";
        }

        return candidate;
    }

    private async Task<bool> SendInviteBestEffortAsync(Company company, User admin, string tempPassword, CancellationToken ct)
    {
        try
        {
            var portalLine = string.IsNullOrWhiteSpace(_smtpOptions.WebPortalUrl)
                ? string.Empty
                : $"\nWeb Dashboard: {_smtpOptions.WebPortalUrl.TrimEnd('/')}/login";

            var body = $"""
                Welcome to Hader (حاضر) SaaS!

                Company: {company.Name}
                Administrator Role: {admin.AdminTier} Administrator
                Email: {admin.Email}
                Temporary Password: {tempPassword}

                For security, you will be required to change your password upon your first sign-in.{portalLine}
                """;

            return await _emailSender.SendAsync(
                admin.Email,
                $"Hader SaaS Account Provisioned - {company.Name}",
                body,
                ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Best-effort onboarding email failed for {Email}.", admin.Email);
            return false;
        }
    }

    private async Task SendRejectionBestEffortAsync(CompanyRegistrationRequest entity, CancellationToken ct)
    {
        try
        {
            var body = $"""
                Hello {entity.PrimaryAdminName},

                Your company registration request for "{entity.CompanyName}" on Hader SaaS was not approved.
                Reason: {entity.RejectionReason}

                You may submit a new registration request after addressing the feedback.
                """;
            await _emailSender.SendAsync(
                entity.PrimaryAdminEmail,
                $"Hader Registration Update - {entity.CompanyName}",
                body,
                ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Best-effort rejection email failed for {Email}.", entity.PrimaryAdminEmail);
        }
    }

    private static string GenerateStrongTemporaryPassword()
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

        // Fisher-Yates shuffle
        for (var i = chars.Length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars);
    }

    private static string NormalizeEmail(string value) => value.Trim().ToLowerInvariant();
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static CompanySummaryDto MapCompanySummary(Company c) => new(
        c.Id,
        c.Name,
        c.Slug,
        c.LegalName,
        c.Email,
        c.Phone,
        c.Address,
        c.Industry,
        c.Status,
        c.ActivatedAtUtc,
        c.CreatedAtUtc);

    private static CompanyRegistrationRequestDto MapRequestDto(CompanyRegistrationRequest r) => new(
        r.Id,
        r.CompanyName,
        r.LegalName,
        r.CompanyEmail,
        r.CompanyPhone,
        r.Address,
        r.Industry,
        r.Notes,
        r.PrimaryAdminName,
        r.PrimaryAdminEmail,
        r.PrimaryAdminPhone,
        r.SecondaryAdminName,
        r.SecondaryAdminEmail,
        r.SecondaryAdminPhone,
        r.Status,
        r.ReviewedById,
        r.ReviewedAtUtc,
        r.RejectionReason,
        r.ApprovedCompanyId,
        r.CreatedAtUtc);

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex SlugRegex();
}
