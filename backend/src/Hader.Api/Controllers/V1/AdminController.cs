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
[Route("api/v1/admin")]
[Authorize(Policy = AuthPolicies.AdminOnly)]
public sealed class AdminController : ControllerBase
{
    private readonly AdminService _adminService;

    public AdminController(AdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardDto>> GetDashboard(CancellationToken ct)
    {
        return Ok(await _adminService.GetDashboardAsync(ct));
    }

    [HttpGet("employees")]
    public async Task<ActionResult<PagedResult<EmployeeListDto>>> GetEmployees(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _adminService.GetEmployeesAsync(search, isActive, page, pageSize, ct));
    }

    [HttpPost("employees")]
    public async Task<ActionResult<EmployeeDetailDto>> CreateEmployee(
        [FromBody] CreateEmployeeRequest request,
        [FromServices] IValidator<CreateEmployeeRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var created = await _adminService.CreateEmployeeAsync(User.GetUserId(), request, ClientIp(), ct);
        return CreatedAtAction(nameof(GetEmployee), new { id = created.Id }, created);
    }

    [HttpGet("employees/{id:guid}")]
    public async Task<ActionResult<EmployeeDetailDto>> GetEmployee(Guid id, CancellationToken ct)
    {
        return Ok(await _adminService.GetEmployeeByIdAsync(id, ct));
    }

    [HttpPut("employees/{id:guid}")]
    public async Task<ActionResult<EmployeeDetailDto>> UpdateEmployee(
        Guid id,
        [FromBody] UpdateEmployeeRequest request,
        [FromServices] IValidator<UpdateEmployeeRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _adminService.UpdateEmployeeAsync(User.GetUserId(), id, request, ClientIp(), ct));
    }

    [HttpPatch("employees/{id:guid}/status")]
    public async Task<ActionResult<EmployeeDetailDto>> UpdateEmployeeStatus(
        Guid id,
        [FromBody] UpdateEmployeeStatusRequest request,
        CancellationToken ct)
    {
        return Ok(await _adminService.UpdateEmployeeStatusAsync(User.GetUserId(), id, request, ClientIp(), ct));
    }

    [HttpPost("employees/{id:guid}/reset-password")]
    public async Task<IActionResult> ResetPassword(
        Guid id,
        [FromBody] ResetPasswordRequest request,
        [FromServices] IValidator<ResetPasswordRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        await _adminService.ResetEmployeePasswordAsync(User.GetUserId(), id, request, ClientIp(), ct);
        return NoContent();
    }

    [HttpPost("employees/{id:guid}/reset-device")]
    public async Task<IActionResult> ResetDevice(Guid id, CancellationToken ct)
    {
        await _adminService.ResetEmployeeDeviceAsync(User.GetUserId(), id, ClientIp(), ct);
        return NoContent();
    }

    [HttpPost("recovery-codes/regenerate")]
    public async Task<ActionResult<RecoveryCodesResponse>> RegenerateRecoveryCodes(CancellationToken ct)
    {
        return Ok(await _adminService.RegenerateRecoveryCodesAsync(User.GetUserId(), ClientIp(), ct));
    }

    [HttpGet("settings")]
    public async Task<ActionResult<CompanySettingsDto>> GetSettings(CancellationToken ct)
    {
        return Ok(await _adminService.GetSettingsAsync(ct));
    }

    [HttpPut("settings")]
    public async Task<ActionResult<CompanySettingsDto>> UpdateSettings(
        [FromBody] UpdateCompanySettingsRequest request,
        [FromServices] IValidator<UpdateCompanySettingsRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _adminService.UpdateSettingsAsync(User.GetUserId(), request, ClientIp(), ct));
    }

    [HttpGet("holidays")]
    public async Task<ActionResult<IReadOnlyList<HolidayDto>>> GetHolidays([FromQuery] int? year, CancellationToken ct)
    {
        return Ok(await _adminService.GetHolidaysAsync(year, ct));
    }

    [HttpPost("holidays")]
    public async Task<ActionResult<HolidayDto>> CreateHoliday(
        [FromBody] CreateHolidayRequest request,
        [FromServices] IValidator<CreateHolidayRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var created = await _adminService.CreateHolidayAsync(User.GetUserId(), request, ClientIp(), ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpDelete("holidays/{id:guid}")]
    public async Task<IActionResult> DeleteHoliday(Guid id, CancellationToken ct)
    {
        await _adminService.DeleteHolidayAsync(User.GetUserId(), id, ClientIp(), ct);
        return NoContent();
    }

    [HttpGet("attendance")]
    public async Task<ActionResult<PagedResult<AttendanceAdminListDto>>> GetAttendance(
        [FromQuery] Guid? employeeId,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] bool missingCheckOutOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _adminService.GetAttendanceAsync(employeeId, from, to, missingCheckOutOnly, page, pageSize, ct));
    }

    [HttpGet("attendance/{id:guid}")]
    public async Task<ActionResult<AttendanceDetailDto>> GetAttendanceDetail(Guid id, CancellationToken ct)
    {
        return Ok(await _adminService.GetAttendanceByIdAsync(id, ct));
    }

    [HttpPut("attendance/{id:guid}")]
    public async Task<ActionResult<AttendanceDetailDto>> ManualEditAttendance(
        Guid id,
        [FromBody] ManualEditAttendanceRequest request,
        [FromServices] IValidator<ManualEditAttendanceRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _adminService.ManualEditAttendanceAsync(User.GetUserId(), id, request, ClientIp(), ct));
    }

    [HttpPost("attendance/manual")]
    public async Task<ActionResult<AttendanceDetailDto>> ManualUpsertAttendance(
        [FromBody] ManualUpsertAttendanceRequest request,
        [FromServices] IValidator<ManualUpsertAttendanceRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _adminService.ManualUpsertAttendanceAsync(User.GetUserId(), request, ClientIp(), ct));
    }

    [HttpGet("reports/monthly")]
    public async Task<ActionResult<IReadOnlyList<EmployeeMonthlyReportDto>>> GetMonthlyReport(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] Guid? employeeId,
        CancellationToken ct = default)
    {
        return Ok(await _adminService.GetMonthlyReportAsync(year, month, employeeId, ct));
    }

    [HttpGet("reports/monthly/export")]
    public async Task<IActionResult> ExportMonthlyReport(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] Guid? employeeId,
        CancellationToken ct = default)
    {
        var (bytes, fileName) = await _adminService.ExportMonthlyReportAsync(year, month, employeeId, ct);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    [HttpGet("audit-logs")]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> GetAuditLogs(
        [FromQuery] Guid? actorId,
        [FromQuery] string? action,
        [FromQuery] string? entity,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _adminService.GetAuditLogsAsync(actorId, action, entity, fromUtc, toUtc, page, pageSize, ct));
    }

    private string? ClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
