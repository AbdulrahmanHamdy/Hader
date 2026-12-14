using Hader.Api.Security;
using Hader.Application.DTOs;
using Hader.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hader.Api.Controllers.V1;

[ApiController]
[Route("api/v1/announcements")]
[Authorize(Policy = AuthPolicies.AuthenticatedAccess)]
public sealed class AnnouncementsController : ControllerBase
{
    private readonly AnnouncementService _announcements;

    public AnnouncementsController(AnnouncementService announcements)
    {
        _announcements = announcements;
    }

    [HttpGet]
    public async Task<ActionResult<AnnouncementsPageDto>> GetActiveAnnouncements(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _announcements.GetActiveAnnouncementsAsync(User.GetUserId(), page, pageSize, ct));
    }

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult<AnnouncementDto>> MarkRead(Guid id, CancellationToken ct)
    {
        return Ok(await _announcements.MarkReadAsync(User.GetUserId(), id, ct));
    }

    [HttpGet("{id:guid}/image")]
    public async Task<IActionResult> GetImage(Guid id, CancellationToken ct)
    {
        var isAdmin = User.IsInRole("Admin");
        var (stream, fileName, contentType) = await _announcements.GetImageAsync(id, isAdmin, ct);
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(stream, contentType, fileName);
    }
}
