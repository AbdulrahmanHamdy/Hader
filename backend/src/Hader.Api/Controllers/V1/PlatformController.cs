using FluentValidation;
using Hader.Api.Security;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Services;
using Hader.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hader.Api.Controllers.V1;

[ApiController]
[Route("api/v1/platform")]
[Authorize(Policy = AuthPolicies.PlatformSuperAdminOnly)]
public sealed class PlatformController : ControllerBase
{
    private readonly PlatformService _platform;
    private readonly IHostEnvironment _env;

    public PlatformController(PlatformService platform, IHostEnvironment env)
    {
        _platform = platform;
        _env = env;
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<PlatformDashboardDto>> GetDashboard(CancellationToken ct)
    {
        return Ok(await _platform.GetDashboardAsync(ct));
    }

    [HttpGet("analytics")]
    public async Task<ActionResult<PlatformAnalyticsDto>> GetAnalytics([FromQuery] int days = 14, CancellationToken ct = default)
    {
        return Ok(await _platform.GetAnalyticsAsync(days, ct));
    }

    [HttpGet("companies")]
    public async Task<ActionResult<PagedResult<PlatformCompanyListItemDto>>> GetCompanies(
        [FromQuery] CompanyStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _platform.GetCompaniesAsync(status, search, page, pageSize, ct));
    }

    [HttpGet("companies/{id:guid}")]
    public async Task<ActionResult<PlatformCompanyDetailDto>> GetCompanyDetail(Guid id, CancellationToken ct)
    {
        return Ok(await _platform.GetCompanyDetailAsync(id, ct));
    }

    [HttpPut("companies/{id:guid}")]
    public async Task<ActionResult<CompanySummaryDto>> UpdateCompanyProfile(
        Guid id,
        [FromBody] UpdateCompanyProfileRequest request,
        [FromServices] IValidator<UpdateCompanyProfileRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _platform.UpdateCompanyProfileAsync(User.GetUserId(), id, request, ClientIp(), ct));
    }

    [HttpPost("companies/{id:guid}/activate")]
    public async Task<ActionResult<CompanySummaryDto>> ActivateCompany(
        Guid id,
        [FromBody] CompanyStatusChangeRequest? request,
        [FromServices] IValidator<CompanyStatusChangeRequest> validator,
        CancellationToken ct)
    {
        var dto = request ?? new CompanyStatusChangeRequest();
        await validator.ValidateAndThrowAsync(dto, ct);
        return Ok(await _platform.ChangeCompanyStatusAsync(User.GetUserId(), id, CompanyStatus.Active, dto, ClientIp(), ct));
    }

    [HttpPost("companies/{id:guid}/suspend")]
    public async Task<ActionResult<CompanySummaryDto>> SuspendCompany(
        Guid id,
        [FromBody] CompanyStatusChangeRequest request,
        [FromServices] IValidator<CompanyStatusChangeRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _platform.ChangeCompanyStatusAsync(User.GetUserId(), id, CompanyStatus.Suspended, request, ClientIp(), ct));
    }

    [HttpPost("companies/{id:guid}/deactivate")]
    public async Task<ActionResult<CompanySummaryDto>> DeactivateCompany(
        Guid id,
        [FromBody] CompanyStatusChangeRequest request,
        [FromServices] IValidator<CompanyStatusChangeRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _platform.ChangeCompanyStatusAsync(User.GetUserId(), id, CompanyStatus.Deactivated, request, ClientIp(), ct));
    }

    [HttpPost("companies/{id:guid}/secondary-admin")]
    public async Task<ActionResult<PlatformAdminSummaryDto>> ProvisionSecondaryAdmin(
        Guid id,
        [FromBody] CompanyAdminProvisionInput request,
        [FromServices] IValidator<CompanyAdminProvisionInput> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created,
            await _platform.ProvisionSecondaryAdminAsync(User.GetUserId(), id, request, ClientIp(), ct));
    }

    [HttpGet("administrators")]
    public async Task<ActionResult<PagedResult<PlatformAdminSummaryDto>>> GetAdministrators(
        [FromQuery] Guid? companyId,
        [FromQuery] bool? isActive,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _platform.GetAdministratorsAsync(companyId, isActive, search, page, pageSize, ct));
    }

    [HttpPut("administrators/{id:guid}")]
    public async Task<ActionResult<PlatformAdminSummaryDto>> UpdateAdministrator(
        Guid id,
        [FromBody] UpdateCompanyAdminRequest request,
        [FromServices] IValidator<UpdateCompanyAdminRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _platform.UpdateAdministratorAsync(User.GetUserId(), id, request, ClientIp(), ct));
    }

    [HttpPatch("administrators/{id:guid}/status")]
    public async Task<ActionResult<PlatformAdminSummaryDto>> UpdateAdministratorStatus(
        Guid id,
        [FromBody] UpdateEmployeeStatusRequest request,
        CancellationToken ct)
    {
        return Ok(await _platform.UpdateAdministratorStatusAsync(User.GetUserId(), id, request, ClientIp(), ct));
    }

    [HttpPost("administrators/{id:guid}/reset-password")]
    public async Task<ActionResult<PlatformResetAdminPasswordResultDto>> ResetAdministratorPassword(
        Guid id,
        [FromBody] PlatformResetAdminPasswordRequest? request,
        [FromServices] IValidator<PlatformResetAdminPasswordRequest> validator,
        CancellationToken ct)
    {
        var dto = request ?? new PlatformResetAdminPasswordRequest();
        await validator.ValidateAndThrowAsync(dto, ct);
        return Ok(await _platform.ResetAdministratorPasswordAsync(User.GetUserId(), id, dto, ClientIp(), ct));
    }

    [HttpPost("administrators/{id:guid}/reset-device")]
    public async Task<IActionResult> ResetAdministratorDevice(Guid id, CancellationToken ct)
    {
        await _platform.ResetAdministratorDeviceAsync(User.GetUserId(), id, ClientIp(), ct);
        return NoContent();
    }

    [HttpGet("activity")]
    public async Task<ActionResult<PagedResult<PlatformActivityItemDto>>> GetActivity(
        [FromQuery] Guid? companyId,
        [FromQuery] string? action,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _platform.GetAuditLogsAsync(companyId, null, action, null, fromUtc, toUtc, page, pageSize, ct));
    }

    [HttpGet("audit-logs")]
    public async Task<ActionResult<PagedResult<PlatformActivityItemDto>>> GetAuditLogs(
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? actorId,
        [FromQuery] string? action,
        [FromQuery] string? entity,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _platform.GetAuditLogsAsync(companyId, actorId, action, entity, fromUtc, toUtc, page, pageSize, ct));
    }

    [HttpGet("settings")]
    public async Task<ActionResult<PlatformSettingsOverviewDto>> GetPlatformSettings(CancellationToken ct)
    {
        return Ok(await _platform.GetPlatformSettingsOverviewAsync(_env.EnvironmentName, ct));
    }

    private string? ClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
