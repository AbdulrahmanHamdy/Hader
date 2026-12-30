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
public sealed class PlatformOnboardingController : ControllerBase
{
    private readonly CompanyOnboardingService _onboarding;

    public PlatformOnboardingController(CompanyOnboardingService onboarding)
    {
        _onboarding = onboarding;
    }

    [HttpPost("companies")]
    public async Task<ActionResult<CompanyProvisionResultDto>> CreateCompany(
        [FromBody] ManualCreateCompanyRequest request,
        [FromServices] IValidator<ManualCreateCompanyRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var result = await _onboarding.ManualCreateCompanyAsync(
            User.GetUserId(),
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet("registration-requests")]
    public async Task<ActionResult<PagedResult<CompanyRegistrationRequestDto>>> GetRegistrationRequests(
        [FromQuery] RegistrationRequestStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _onboarding.GetRegistrationRequestsAsync(status, search, page, pageSize, ct));
    }

    [HttpGet("registration-requests/{id:guid}")]
    public async Task<ActionResult<CompanyRegistrationRequestDto>> GetRegistrationRequest(Guid id, CancellationToken ct)
    {
        return Ok(await _onboarding.GetRegistrationRequestByIdAsync(id, ct));
    }

    [HttpPost("registration-requests/{id:guid}/approve")]
    public async Task<ActionResult<CompanyProvisionResultDto>> ApproveRegistration(
        Guid id,
        [FromBody] ApproveRegistrationRequest? request,
        [FromServices] IValidator<ApproveRegistrationRequest> validator,
        CancellationToken ct)
    {
        var dto = request ?? new ApproveRegistrationRequest();
        await validator.ValidateAndThrowAsync(dto, ct);
        return Ok(await _onboarding.ApproveRegistrationAsync(
            User.GetUserId(),
            id,
            dto,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct));
    }

    [HttpPost("registration-requests/{id:guid}/reject")]
    public async Task<ActionResult<CompanyRegistrationRequestDto>> RejectRegistration(
        Guid id,
        [FromBody] RejectRequestDto request,
        [FromServices] IValidator<RejectRequestDto> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _onboarding.RejectRegistrationAsync(
            User.GetUserId(),
            id,
            request.Reason,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct));
    }
}
