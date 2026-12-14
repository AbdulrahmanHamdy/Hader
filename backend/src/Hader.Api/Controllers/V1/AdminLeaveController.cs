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
[Route("api/v1/admin/leave")]
[Authorize(Policy = AuthPolicies.AdminOnly)]
public sealed class AdminLeaveController : ControllerBase
{
    private readonly LeaveService _leaveService;

    public AdminLeaveController(LeaveService leaveService)
    {
        _leaveService = leaveService;
    }

    [HttpGet("requests")]
    public async Task<ActionResult<PagedResult<LeaveRequestDto>>> GetRequests(
        [FromQuery] Guid? employeeId,
        [FromQuery] RequestStatus? status,
        [FromQuery] LeaveType? type,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _leaveService.GetAdminRequestsAsync(employeeId, status, type, from, to, page, pageSize, ct));
    }

    [HttpPost("requests/{id:guid}/approve")]
    public async Task<ActionResult<LeaveRequestDto>> Approve(Guid id, CancellationToken ct)
    {
        return Ok(await _leaveService.ApproveAsync(
            User.GetUserId(),
            id,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct));
    }

    [HttpPost("requests/{id:guid}/reject")]
    public async Task<ActionResult<LeaveRequestDto>> Reject(
        Guid id,
        [FromBody] RejectRequestDto request,
        [FromServices] IValidator<RejectRequestDto> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _leaveService.RejectAsync(
            User.GetUserId(),
            id,
            request.Reason,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct));
    }

    [HttpPost("requests/{id:guid}/cancel")]
    public async Task<ActionResult<LeaveRequestDto>> CancelApproved(
        Guid id,
        [FromBody] CancelApprovedLeaveDto? request,
        CancellationToken ct)
    {
        return Ok(await _leaveService.CancelApprovedAsync(
            User.GetUserId(),
            id,
            request?.Reason,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct));
    }

    [HttpGet("balances")]
    public async Task<ActionResult<PagedResult<LeaveBalanceDto>>> GetBalances(
        [FromQuery] int? year,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _leaveService.GetAdminBalancesAsync(year, page, pageSize, ct));
    }

    [HttpPut("balances/{userId:guid}")]
    public async Task<ActionResult<LeaveBalanceDto>> SetBalance(
        Guid userId,
        [FromQuery] int? year,
        [FromBody] SetLeaveBalanceRequest request,
        [FromServices] IValidator<SetLeaveBalanceRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var targetYear = year ?? DateTime.UtcNow.Year;
        return Ok(await _leaveService.SetBalanceAsync(
            User.GetUserId(),
            userId,
            targetYear,
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct));
    }
}
