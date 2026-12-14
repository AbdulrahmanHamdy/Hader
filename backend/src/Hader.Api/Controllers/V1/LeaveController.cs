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
[Route("api/v1/leave")]
public sealed class LeaveController : ControllerBase
{
    private readonly LeaveService _leaveService;

    public LeaveController(LeaveService leaveService)
    {
        _leaveService = leaveService;
    }

    [HttpGet("balance")]
    [Authorize(Policy = AuthPolicies.EmployeeOnly)]
    public async Task<ActionResult<LeaveBalanceDto>> GetMyBalance([FromQuery] int? year, CancellationToken ct)
    {
        return Ok(await _leaveService.GetMyBalanceAsync(User.GetUserId(), year, ct));
    }

    [HttpGet("requests")]
    [Authorize(Policy = AuthPolicies.EmployeeOnly)]
    public async Task<ActionResult<PagedResult<LeaveRequestDto>>> GetMyRequests(
        [FromQuery] RequestStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _leaveService.GetMyRequestsAsync(User.GetUserId(), status, page, pageSize, ct));
    }

    [HttpPost("requests")]
    [Authorize(Policy = AuthPolicies.EmployeeOnly)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<LeaveRequestDto>> CreateRequest(
        [FromForm] CreateLeaveForm form,
        [FromServices] IValidator<CreateLeaveRequestDto> validator,
        CancellationToken ct)
    {
        var dto = new CreateLeaveRequestDto(
            form.Type,
            form.StartDate,
            form.EndDate,
            form.PermissionMinutes,
            form.Reason);

        await validator.ValidateAndThrowAsync(dto, ct);

        await using var stream = form.Attachment?.OpenReadStream();
        var created = await _leaveService.CreateRequestAsync(
            User.GetUserId(),
            dto,
            stream,
            form.Attachment?.FileName,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct);

        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPost("requests/{id:guid}/cancel")]
    [Authorize(Policy = AuthPolicies.EmployeeOnly)]
    public async Task<ActionResult<LeaveRequestDto>> CancelRequest(Guid id, CancellationToken ct)
    {
        var cancelled = await _leaveService.CancelMyRequestAsync(
            User.GetUserId(),
            id,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct);
        return Ok(cancelled);
    }

    [HttpGet("requests/{id:guid}/attachment")]
    [Authorize(Policy = AuthPolicies.AuthenticatedAccess)]
    public async Task<IActionResult> DownloadAttachment(Guid id, CancellationToken ct)
    {
        var isAdmin = User.IsInRole("Admin");
        var (stream, fileName, contentType) = await _leaveService.GetAttachmentAsync(
            User.GetUserId(),
            isAdmin,
            id,
            ct);
        return File(stream, contentType, fileName);
    }

    public sealed class CreateLeaveForm
    {
        public LeaveType Type { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public int? PermissionMinutes { get; set; }
        public string Reason { get; set; } = string.Empty;
        public IFormFile? Attachment { get; set; }
    }
}
