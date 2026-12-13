using FluentValidation;
using Hader.Api.Middleware;
using Hader.Api.Security;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hader.Api.Controllers.V1;

[ApiController]
[Route("api/v1/attendance")]
[Authorize(Policy = AuthPolicies.EmployeeOnly)]
public sealed class AttendanceController : ControllerBase
{
    private readonly AttendanceService _attendanceService;

    public AttendanceController(AttendanceService attendanceService)
    {
        _attendanceService = attendanceService;
    }

    [HttpGet("status")]
    public async Task<ActionResult<AttendanceStatusDto>> GetStatus(CancellationToken ct)
    {
        var result = await _attendanceService.GetStatusAsync(User.GetUserId(), ct);
        return Ok(result);
    }

    [HttpPost("check-in")]
    public async Task<ActionResult<AttendanceDto>> CheckIn(
        [FromBody] CheckAttendanceRequest request,
        [FromServices] IValidator<CheckAttendanceRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var result = await _attendanceService.CheckInAsync(
            User.GetUserId(),
            User.GetDeviceId(),
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("check-out")]
    public async Task<ActionResult<AttendanceDto>> CheckOut(
        [FromBody] CheckAttendanceRequest request,
        [FromServices] IValidator<CheckAttendanceRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var result = await _attendanceService.CheckOutAsync(
            User.GetUserId(),
            User.GetDeviceId(),
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct);
        return Ok(result);
    }

    [HttpGet("me")]
    public async Task<ActionResult<PagedResult<AttendanceDto>>> GetMyHistory(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _attendanceService.GetMyHistoryAsync(User.GetUserId(), from, to, page, pageSize, ct);
        return Ok(result);
    }

    [HttpGet("me/summary")]
    public async Task<ActionResult<MonthlySummaryDto>> GetMySummary(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken ct = default)
    {
        var result = await _attendanceService.GetMyMonthlySummaryAsync(User.GetUserId(), year, month, ct);
        return Ok(result);
    }
}
