using FluentValidation;
using Hader.Api.Security;
using Hader.Application.DTOs;
using Hader.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hader.Api.Controllers.V1;

[ApiController]
[Route("api/v1/notifications")]
[Authorize(Policy = AuthPolicies.AuthenticatedAccess)]
public sealed class NotificationsController : ControllerBase
{
    private readonly NotificationService _notifications;

    public NotificationsController(NotificationService notifications)
    {
        _notifications = notifications;
    }

    [HttpGet]
    public async Task<ActionResult<NotificationsPageDto>> GetMyNotifications(
        [FromQuery] bool? unreadOnly,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _notifications.GetMyNotificationsAsync(User.GetUserId(), unreadOnly, page, pageSize, ct));
    }

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult<NotificationDto>> MarkRead(Guid id, CancellationToken ct)
    {
        return Ok(await _notifications.MarkReadAsync(User.GetUserId(), id, ct));
    }

    [HttpPost("read-all")]
    public async Task<ActionResult<object>> MarkAllRead(CancellationToken ct)
    {
        var count = await _notifications.MarkAllReadAsync(User.GetUserId(), ct);
        return Ok(new { updatedCount = count });
    }

    [HttpPut("push-token")]
    [Authorize(Policy = AuthPolicies.MobileAuthenticatedAccess)]
    public async Task<IActionResult> RegisterPushToken(
        [FromBody] RegisterPushTokenRequest request,
        [FromServices] IValidator<RegisterPushTokenRequest> validator,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        await _notifications.RegisterPushTokenAsync(User.GetUserId(), User.GetDeviceId(), request, ct);
        return NoContent();
    }

    [HttpGet("reminder-schedule")]
    public async Task<ActionResult<ReminderScheduleDto>> GetReminderSchedule(CancellationToken ct)
    {
        return Ok(await _notifications.GetReminderScheduleAsync(User.GetUserId(), ct));
    }
}
