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
[Route("api/v1/corrections")]
[Authorize(Policy = AuthPolicies.EmployeeOnly)]
public sealed class CorrectionsController : ControllerBase
{
    private readonly CorrectionService _service;

    public CorrectionsController(CorrectionService service)
    {
        _service = service;
    }

    [HttpGet("me")]
    public async Task<ActionResult<PagedResult<CorrectionRequestDto>>> GetMyRequests(
        [FromQuery] RequestStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _service.GetMyRequestsAsync(User.GetUserId(), status, page, pageSize, ct));
    }

    [HttpPost]
    public async Task<ActionResult<CorrectionRequestDto>> Create(
        [FromBody] CreateCorrectionRequestDto request,
        [FromServices] IValidator<CreateCorrectionRequestDto> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var created = await _service.CreateRequestAsync(
            User.GetUserId(),
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<CorrectionRequestDto>> Cancel(Guid id, CancellationToken ct)
    {
        var result = await _service.CancelMyRequestAsync(
            User.GetUserId(),
            id,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct);
        return Ok(result);
    }
}
