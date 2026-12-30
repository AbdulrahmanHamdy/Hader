using FluentValidation;
using Hader.Application.DTOs;
using Hader.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Hader.Api.Controllers.V1;

[ApiController]
[Route("api/v1/public/company-registrations")]
[AllowAnonymous]
public sealed class PublicCompanyRegistrationsController : ControllerBase
{
    private readonly CompanyOnboardingService _onboarding;

    public PublicCompanyRegistrationsController(CompanyOnboardingService onboarding)
    {
        _onboarding = onboarding;
    }

    [HttpPost]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult<PublicCompanyRegistrationReceiptDto>> Submit(
        [FromBody] PublicCompanyRegistrationRequest request,
        [FromServices] IValidator<PublicCompanyRegistrationRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var receipt = await _onboarding.SubmitPublicRegistrationAsync(
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct);
        return StatusCode(StatusCodes.Status201Created, receipt);
    }
}
