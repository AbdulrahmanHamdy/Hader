using Hader.Api.Security;
using Hader.Application.DTOs;
using Hader.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hader.Api.Controllers.V1;

[ApiController]
[Route("api/v1/payroll")]
[Authorize(Policy = AuthPolicies.EmployeeOnly)]
public sealed class PayrollController : ControllerBase
{
    private readonly PayrollService _payroll;

    public PayrollController(PayrollService payroll)
    {
        _payroll = payroll;
    }

    [HttpGet("me")]
    public async Task<ActionResult<IReadOnlyList<PayrollItemDto>>> GetMyPayslips(CancellationToken ct)
    {
        return Ok(await _payroll.GetMyPayslipsAsync(User.GetUserId(), ct));
    }

    [HttpGet("me/{year:int}/{month:int}")]
    public async Task<ActionResult<PayrollItemDto>> GetMyPayslip(int year, int month, CancellationToken ct)
    {
        return Ok(await _payroll.GetMyPayslipAsync(User.GetUserId(), year, month, ct));
    }
}
