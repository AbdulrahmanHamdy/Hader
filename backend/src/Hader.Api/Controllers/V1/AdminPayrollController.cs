using FluentValidation;
using Hader.Api.Security;
using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hader.Api.Controllers.V1;

[ApiController]
[Route("api/v1/admin/payroll")]
[Authorize(Policy = AuthPolicies.AdminOnly)]
public sealed class AdminPayrollController : ControllerBase
{
    private readonly PayrollService _payroll;

    public AdminPayrollController(PayrollService payroll)
    {
        _payroll = payroll;
    }

    [HttpGet("rules")]
    public async Task<ActionResult<PayrollRuleDto>> GetRules(CancellationToken ct)
    {
        return Ok(await _payroll.GetRulesAsync(ct));
    }

    [HttpPut("rules")]
    public async Task<ActionResult<PayrollRuleDto>> UpdateRules(
        [FromBody] UpdatePayrollRuleRequest request,
        [FromServices] IValidator<UpdatePayrollRuleRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _payroll.UpdateRulesAsync(
            User.GetUserId(),
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct));
    }

    [HttpGet("salaries")]
    public async Task<ActionResult<PagedResult<SalaryProfileDto>>> GetSalaries(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        return Ok(await _payroll.GetSalaryProfilesAsync(page, pageSize, ct));
    }

    [HttpPut("salaries/{userId:guid}")]
    public async Task<ActionResult<SalaryProfileDto>> SetSalary(
        Guid userId,
        [FromBody] SetSalaryProfileRequest request,
        [FromServices] IValidator<SetSalaryProfileRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _payroll.SetSalaryProfileAsync(
            User.GetUserId(),
            userId,
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct));
    }

    [HttpGet("runs/{year:int}/{month:int}")]
    public async Task<ActionResult<PayrollRunDto>> GetRun(int year, int month, CancellationToken ct)
    {
        var run = await _payroll.GetRunAsync(year, month, ct);
        return run is null ? NotFound() : Ok(run);
    }

    [HttpPost("runs/{year:int}/{month:int}/generate")]
    public async Task<ActionResult<PayrollRunDto>> GenerateDraft(int year, int month, CancellationToken ct)
    {
        return Ok(await _payroll.GenerateDraftAsync(
            User.GetUserId(),
            year,
            month,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct));
    }

    [HttpPut("items/{itemId:guid}/adjustment")]
    public async Task<ActionResult<PayrollItemDto>> AdjustItem(
        Guid itemId,
        [FromBody] AdjustPayrollItemRequest request,
        [FromServices] IValidator<AdjustPayrollItemRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Ok(await _payroll.AdjustItemAsync(
            User.GetUserId(),
            itemId,
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct));
    }

    [HttpPost("runs/{year:int}/{month:int}/lock")]
    public async Task<ActionResult<PayrollRunDto>> LockRun(int year, int month, CancellationToken ct)
    {
        return Ok(await _payroll.LockRunAsync(
            User.GetUserId(),
            year,
            month,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct));
    }

    [HttpGet("runs/{year:int}/{month:int}/export")]
    public async Task<IActionResult> ExportRun(int year, int month, CancellationToken ct)
    {
        var (bytes, fileName) = await _payroll.ExportRunAsync(year, month, ct);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }
}
