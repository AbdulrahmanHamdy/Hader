using FluentValidation;
using Hader.Api.Middleware;
using Hader.Api.Security;
using Hader.Application.DTOs;
using Hader.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Hader.Api.Controllers.V1;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        [FromServices] IValidator<LoginRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var result = await _authService.LoginAsync(request, GetClientIp(), ct);
        return Ok(result);
    }

    [HttpPost("recovery-login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult<LoginResponse>> RecoveryLogin(
        [FromBody] RecoveryLoginRequest request,
        [FromServices] IValidator<RecoveryLoginRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var result = await _authService.RecoveryLoginAsync(request, GetClientIp(), ct);
        return Ok(result);
    }

    [HttpPost("change-password")]
    [Authorize(Policy = AuthPolicies.ChangePasswordAny)]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult<ChangePasswordResponse>> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        [FromServices] IValidator<ChangePasswordRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var result = await _authService.ChangePasswordAsync(
            User.GetUserId(),
            User.IsOnboardingChangePassword(),
            request,
            GetClientIp(),
            ct);
        return Ok(result);
    }

    [HttpPost("register-device")]
    [Authorize(Policy = AuthPolicies.OnboardingRegisterDevice)]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult<RegisterDeviceResponse>> RegisterDevice(
        [FromBody] RegisterDeviceRequest request,
        [FromServices] IValidator<RegisterDeviceRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var result = await _authService.RegisterDeviceAsync(User.GetUserId(), request, GetClientIp(), ct);
        return Ok(result);
    }

    [HttpPost("challenge")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult<ChallengeResponse>> CreateChallenge(
        [FromBody] CreateChallengeRequest request,
        CancellationToken ct)
    {
        var userId = User.Identity?.IsAuthenticated == true ? User.TryGetUserId() : null;
        var deviceId = User.Identity?.IsAuthenticated == true ? User.TryGetDeviceId() : null;
        var result = await _authService.CreateChallengeAsync(request, userId, deviceId, ct);
        return Ok(result);
    }

    [HttpPost("verify")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult<AuthTokenResponse>> Verify(
        [FromBody] VerifyChallengeRequest request,
        [FromServices] IValidator<VerifyChallengeRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var isRegOnboarding = User.Identity?.IsAuthenticated == true &&
                              User.GetTokenUse() == Hader.Application.Interfaces.TokenScopes.OnboardingRegisterDevice;
        var onboardingUserId = isRegOnboarding ? User.TryGetUserId() : null;
        var result = await _authService.VerifyChallengeAsync(request, isRegOnboarding, onboardingUserId, GetClientIp(), ct);
        return Ok(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult<AuthTokenResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken ct)
    {
        var result = await _authService.RefreshAsync(request, GetClientIp(), ct);
        return Ok(result);
    }

    [HttpPost("logout")]
    [Authorize(Policy = AuthPolicies.MobileAuthenticatedAccess)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken ct)
    {
        await _authService.LogoutAsync(User.GetUserId(), User.GetDeviceId(), request, GetClientIp(), ct);
        return NoContent();
    }

    [HttpPost("web/login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult<WebLoginResponse>> WebLogin(
        [FromBody] LoginRequest request,
        [FromServices] IValidator<LoginRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var ua = Request.Headers.UserAgent.ToString();
        return Ok(await _authService.WebLoginAsync(request, ua, GetClientIp(), ct));
    }

    [HttpPost("web/change-password")]
    [Authorize(Policy = AuthPolicies.ChangePasswordAny)]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult<ChangePasswordResponse>> WebChangePassword(
        [FromBody] ChangePasswordRequest request,
        [FromServices] IValidator<ChangePasswordRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var result = await _authService.ChangeWebPasswordAsync(
            User.GetUserId(),
            User.IsOnboardingChangePassword(),
            request,
            GetClientIp(),
            ct);
        return Ok(result);
    }

    [HttpPost("web/refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult<AuthTokenResponse>> WebRefresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken ct)
    {
        return Ok(await _authService.WebRefreshAsync(request, GetClientIp(), ct));
    }

    [HttpPost("web/logout")]
    [Authorize(Policy = AuthPolicies.ChangePasswordAny)]
    public async Task<IActionResult> WebLogout([FromBody] LogoutRequest? request, CancellationToken ct)
    {
        var webSessionId = User.TryGetWebSessionId();
        if (!webSessionId.HasValue)
        {
            return NoContent();
        }
        await _authService.WebLogoutAsync(User.GetUserId(), webSessionId.Value, request, GetClientIp(), ct);
        return NoContent();
    }

    private string? GetClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
