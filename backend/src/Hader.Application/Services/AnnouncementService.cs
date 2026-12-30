using Hader.Application.Common;
using Hader.Application.DTOs;
using Hader.Application.Interfaces;
using Hader.Domain.Common;
using Hader.Domain.Entities;
using Hader.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Hader.Application.Services;

public sealed class AnnouncementService
{
    private readonly IHaderDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IPrivateFileStorage _files;
    private readonly IAuditLogger _audit;
    private readonly NotificationService _notifications;

    public AnnouncementService(
        IHaderDbContext db,
        ITenantContext tenant,
        IDateTimeProvider clock,
        IPrivateFileStorage files,
        IAuditLogger audit,
        NotificationService notifications)
    {
        _db = db;
        _tenant = tenant;
        _clock = clock;
        _files = files;
        _audit = audit;
        _notifications = notifications;
    }

    public async Task<AnnouncementsPageDto> GetActiveAnnouncementsAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);

        var activeQuery = _db.Announcements
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId && (a.ExpiresAtUtc == null || a.ExpiresAtUtc > now));

        var total = await activeQuery.CountAsync(ct);

        var readActiveCount = await activeQuery
            .CountAsync(a => a.Reads.Any(r => r.UserId == userId), ct);

        var items = await activeQuery
            .Include(a => a.CreatedBy)
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.CreatedAtUtc)
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .ToListAsync(ct);

        var pageIds = items.Select(i => i.Id).ToList();
        var readsById = await _db.AnnouncementReads
            .AsNoTracking()
            .Where(r => r.CompanyId == companyId && r.UserId == userId && pageIds.Contains(r.AnnouncementId))
            .ToDictionaryAsync(r => r.AnnouncementId, r => r.ReadAtUtc, ct);

        var dtos = items.Select(a =>
        {
            var hasRead = readsById.TryGetValue(a.Id, out var readAt);
            return MapDto(a, now, isRead: hasRead, readAtUtc: hasRead ? readAt : null);
        }).ToList();

        var totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)normSize);
        return new AnnouncementsPageDto(
            dtos,
            normPage,
            normSize,
            total,
            totalPages,
            Math.Max(0, total - readActiveCount));
    }

    public async Task<AnnouncementDto> MarkReadAsync(
        Guid userId,
        Guid announcementId,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var entity = await _db.Announcements
            .AsNoTracking()
            .Include(a => a.CreatedBy)
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.Id == announcementId, ct)
            ?? throw AppException.NotFound("Announcement not found.");

        if (entity.ExpiresAtUtc.HasValue && entity.ExpiresAtUtc.Value <= now)
        {
            throw AppException.NotFound("Announcement not found.");
        }

        var existingRead = await _db.AnnouncementReads
            .FirstOrDefaultAsync(r => r.CompanyId == companyId && r.AnnouncementId == announcementId && r.UserId == userId, ct);

        if (existingRead is null)
        {
            existingRead = new AnnouncementRead
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                AnnouncementId = announcementId,
                UserId = userId,
                ReadAtUtc = now
            };
            _db.AnnouncementReads.Add(existingRead);
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Concurrent read on same announcement: load existing timestamp
                var concurrent = await _db.AnnouncementReads
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.CompanyId == companyId && r.AnnouncementId == announcementId && r.UserId == userId, ct);
                return MapDto(entity, now, isRead: true, readAtUtc: concurrent?.ReadAtUtc ?? now);
            }
        }

        return MapDto(entity, now, isRead: true, readAtUtc: existingRead.ReadAtUtc);
    }

    public async Task<(Stream Stream, string FileName, string ContentType)> GetImageAsync(
        Guid announcementId,
        bool isAdmin,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var entity = await _db.Announcements
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.Id == announcementId, ct)
            ?? throw AppException.NotFound("Announcement not found.");

        if (!isAdmin && entity.ExpiresAtUtc.HasValue && entity.ExpiresAtUtc.Value <= now)
        {
            throw AppException.NotFound("Announcement not found.");
        }

        if (string.IsNullOrWhiteSpace(entity.AttachmentPath) || string.IsNullOrWhiteSpace(entity.AttachmentContentType))
        {
            throw AppException.NotFound("No image attached to this announcement.");
        }

        var stream = await _files.OpenReadAsync(entity.AttachmentPath, ct)
            ?? throw AppException.NotFound("Announcement image not found.");

        return (stream, entity.AttachmentFileName ?? "image", entity.AttachmentContentType);
    }

    public async Task<AnnouncementsPageDto> GetAdminAnnouncementsAsync(
        bool includeExpired,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var (normPage, normSize) = PaginationDefaults.Normalize(page, pageSize);

        var query = _db.Announcements
            .AsNoTracking()
            .Include(a => a.CreatedBy)
            .Where(a => a.CompanyId == companyId);

        if (!includeExpired)
        {
            query = query.Where(a => a.ExpiresAtUtc == null || a.ExpiresAtUtc > now);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.CreatedAtUtc)
            .Skip((normPage - 1) * normSize)
            .Take(normSize)
            .ToListAsync(ct);

        var totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)normSize);
        return new AnnouncementsPageDto(
            items.Select(a => MapDto(a, now, isRead: true, readAtUtc: null)).ToList(),
            normPage,
            normSize,
            total,
            totalPages,
            0);
    }

    public async Task<AnnouncementDto> CreateAsync(
        Guid adminId,
        CreateAnnouncementRequest request,
        Stream? imageStream,
        string? imageFileName,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var admin = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.CompanyId == companyId && u.Id == adminId, ct)
            ?? throw AppException.NotFound("Admin user not found.");

        DateTime? expiresUtc = request.ExpiresAtUtc.HasValue
            ? DateTime.SpecifyKind(request.ExpiresAtUtc.Value, DateTimeKind.Utc)
            : null;

        if (expiresUtc.HasValue && expiresUtc.Value <= now)
        {
            throw AppException.BadRequest(ErrorCodes.ValidationError, "Expiry timestamp must be in the future.");
        }

        StoredFileMetadata? storedImage = null;
        if (imageStream is not null && !string.IsNullOrWhiteSpace(imageFileName))
        {
            storedImage = await _files.SaveValidatedFileAsync(imageStream, imageFileName, allowPdf: false, ct);
        }

        var entity = new Announcement
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Title = request.Title.Trim(),
            Body = request.Body.Trim(),
            IsPinned = request.IsPinned,
            ExpiresAtUtc = expiresUtc,
            AttachmentPath = storedImage?.RelativePath,
            AttachmentFileName = storedImage?.SanitizedFileName,
            AttachmentContentType = storedImage?.ContentType,
            CreatedById = adminId,
            CreatedAtUtc = now
        };

        try
        {
            _db.Announcements.Add(entity);
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            await _files.DeleteAsync(storedImage?.RelativePath, ct);
            throw;
        }

        await _audit.LogAsync(
            adminId,
            "ANNOUNCEMENT_CREATED",
            "Announcement",
            entity.Id.ToString(),
            null,
            new { entity.Title, entity.IsPinned, entity.ExpiresAtUtc, HasImage = storedImage is not null },
            ipAddress,
            ct,
            companyId);

        await _notifications.NotifyAllActiveEmployeesAsync(
            companyId,
            NotificationType.AnnouncementPublished,
            "New Company Announcement",
            "A new announcement has been posted in Hader.",
            "Announcement",
            entity.Id,
            ct);

        entity.CreatedBy = admin;
        return MapDto(entity, now, isRead: true, readAtUtc: null);
    }

    public async Task<AnnouncementDto> UpdateAsync(
        Guid adminId,
        Guid id,
        UpdateAnnouncementRequest request,
        Stream? imageStream,
        string? imageFileName,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var now = _clock.UtcNow;
        var entity = await _db.Announcements
            .Include(a => a.CreatedBy)
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.Id == id, ct)
            ?? throw AppException.NotFound("Announcement not found.");

        DateTime? expiresUtc = request.ExpiresAtUtc.HasValue
            ? DateTime.SpecifyKind(request.ExpiresAtUtc.Value, DateTimeKind.Utc)
            : null;

        var oldSnapshot = new
        {
            entity.Title,
            entity.IsPinned,
            entity.ExpiresAtUtc,
            HasImage = !string.IsNullOrWhiteSpace(entity.AttachmentPath)
        };

        StoredFileMetadata? newImage = null;
        string? oldImageToDelete = null;

        if (imageStream is not null && !string.IsNullOrWhiteSpace(imageFileName))
        {
            newImage = await _files.SaveValidatedFileAsync(imageStream, imageFileName, allowPdf: false, ct);
            oldImageToDelete = entity.AttachmentPath;
            entity.AttachmentPath = newImage.RelativePath;
            entity.AttachmentFileName = newImage.SanitizedFileName;
            entity.AttachmentContentType = newImage.ContentType;
        }
        else if (request.RemoveImage && !string.IsNullOrWhiteSpace(entity.AttachmentPath))
        {
            oldImageToDelete = entity.AttachmentPath;
            entity.AttachmentPath = null;
            entity.AttachmentFileName = null;
            entity.AttachmentContentType = null;
        }

        entity.Title = request.Title.Trim();
        entity.Body = request.Body.Trim();
        entity.IsPinned = request.IsPinned;
        entity.ExpiresAtUtc = expiresUtc;
        entity.UpdatedAtUtc = now;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            await _files.DeleteAsync(newImage?.RelativePath, ct);
            throw;
        }

        if (!string.IsNullOrWhiteSpace(oldImageToDelete))
        {
            await _files.DeleteAsync(oldImageToDelete, ct);
        }

        await _audit.LogAsync(
            adminId,
            "ANNOUNCEMENT_UPDATED",
            "Announcement",
            entity.Id.ToString(),
            oldSnapshot,
            new
            {
                entity.Title,
                entity.IsPinned,
                entity.ExpiresAtUtc,
                HasImage = !string.IsNullOrWhiteSpace(entity.AttachmentPath)
            },
            ipAddress,
            ct,
            companyId);

        return MapDto(entity, now, isRead: true, readAtUtc: null);
    }

    public async Task DeleteAsync(
        Guid adminId,
        Guid id,
        string? ipAddress,
        CancellationToken ct)
    {
        var companyId = _tenant.RequireCompanyId();
        var entity = await _db.Announcements
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.Id == id, ct)
            ?? throw AppException.NotFound("Announcement not found.");

        var imageToDelete = entity.AttachmentPath;
        var titleSnapshot = entity.Title;

        _db.Announcements.Remove(entity);
        await _db.SaveChangesAsync(ct);

        await _files.DeleteAsync(imageToDelete, ct);

        await _audit.LogAsync(
            adminId,
            "ANNOUNCEMENT_DELETED",
            "Announcement",
            id.ToString(),
            new { Title = titleSnapshot },
            null,
            ipAddress,
            ct,
            companyId);
    }

    private static AnnouncementDto MapDto(
        Announcement a,
        DateTime now,
        bool isRead,
        DateTime? readAtUtc)
    {
        var isExpired = a.ExpiresAtUtc.HasValue && a.ExpiresAtUtc.Value <= now;
        return new AnnouncementDto(
            a.Id,
            a.Title,
            a.Body,
            a.IsPinned,
            a.ExpiresAtUtc,
            !string.IsNullOrWhiteSpace(a.AttachmentPath),
            a.AttachmentFileName,
            a.CreatedBy?.FullName ?? string.Empty,
            a.CreatedAtUtc,
            a.UpdatedAtUtc,
            isRead,
            readAtUtc,
            isExpired);
    }
}
