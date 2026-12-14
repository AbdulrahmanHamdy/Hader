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
[Route("api/v1/admin/corrections")]
[Authorize(Policy = AuthPolicies.AdminOnly)]
public sealed class AdminCorrectionsController : ControllerBase
{
    private readonly CorrectionService _service;

    public AdminCorrectionsController(CorrectionService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<CorrectionRequestDto>>> GetRequests(
        [FromQuery] Guid? employeeId,
        [FromQuery] RequestStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _service.GetAdminRequestsAsync(employeeId, status, page, pageSize, ct));
    }

    [HttpPost("{id:guid}/approve")]
    public async Task<ActionResult<CorrectionRequestDto>> Approve(Guid id, CancellationToken ct)
    {
        return Ok(await _service.ApproveAsync(
            User.GetUserId(),
            id,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct));
    }

    [HttpPost("{id:guid}/reject")]
    public async Task<ActionResult<CorrectionRequestDto>> Reject(
        Guid id,
        [FromBody] RejectRequestDto request,
        [FromServices] IValidator<RejectRequestDto> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _service.RejectAsync(
            User.GetUserId(),
            id,
            request.Reason,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct));
    }
}
