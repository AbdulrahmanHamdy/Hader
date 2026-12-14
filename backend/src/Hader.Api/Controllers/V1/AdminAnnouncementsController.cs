using FluentValidation;
using Hader.Api.Security;
using Hader.Application.DTOs;
using Hader.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hader.Api.Controllers.V1;

[ApiController]
[Route("api/v1/admin/announcements")]
[Authorize(Policy = AuthPolicies.AdminOnly)]
public sealed class AdminAnnouncementsController : ControllerBase
{
    private readonly AnnouncementService _announcements;

    public AdminAnnouncementsController(AnnouncementService announcements)
    {
        _announcements = announcements;
    }

    [HttpGet]
    public async Task<ActionResult<AnnouncementsPageDto>> GetAdminAnnouncements(
        [FromQuery] bool includeExpired = true,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _announcements.GetAdminAnnouncementsAsync(includeExpired, page, pageSize, ct));
    }

    [HttpPost]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<AnnouncementDto>> CreateAnnouncement(
        [FromForm] CreateAnnouncementForm form,
        [FromServices] IValidator<CreateAnnouncementRequest> validator,
        CancellationToken ct)
    {
        var dto = new CreateAnnouncementRequest(
            form.Title,
            form.Body,
            form.IsPinned,
            form.ExpiresAtUtc);

        await validator.ValidateAndThrowAsync(dto, ct);

        await using var stream = form.Image?.OpenReadStream();
        var created = await _announcements.CreateAsync(
            User.GetUserId(),
            dto,
            stream,
            form.Image?.FileName,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct);

        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:guid}")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<AnnouncementDto>> UpdateAnnouncement(
        Guid id,
        [FromForm] UpdateAnnouncementForm form,
        [FromServices] IValidator<UpdateAnnouncementRequest> validator,
        CancellationToken ct)
    {
        var dto = new UpdateAnnouncementRequest(
            form.Title,
            form.Body,
            form.IsPinned,
            form.ExpiresAtUtc,
            form.RemoveImage);

        await validator.ValidateAndThrowAsync(dto, ct);

        await using var stream = form.Image?.OpenReadStream();
        var updated = await _announcements.UpdateAsync(
            User.GetUserId(),
            id,
            dto,
            stream,
            form.Image?.FileName,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct);

        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAnnouncement(Guid id, CancellationToken ct)
    {
        await _announcements.DeleteAsync(
            User.GetUserId(),
            id,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct);
        return NoContent();
    }

    public sealed class CreateAnnouncementForm
    {
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public bool IsPinned { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
        public IFormFile? Image { get; set; }
    }

    public sealed class UpdateAnnouncementForm
    {
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public bool IsPinned { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
        public bool RemoveImage { get; set; }
        public IFormFile? Image { get; set; }
    }
}
