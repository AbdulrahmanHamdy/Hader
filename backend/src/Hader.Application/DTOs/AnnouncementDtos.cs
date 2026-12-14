namespace Hader.Application.DTOs;

public sealed record AnnouncementDto(
    Guid Id,
    string Title,
    string Body,
    bool IsPinned,
    DateTime? ExpiresAtUtc,
    bool HasImage,
    string? ImageFileName,
    string CreatedByName,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    bool IsRead,
    DateTime? ReadAtUtc,
    bool IsExpired);

public sealed record AnnouncementsPageDto(
    IReadOnlyList<AnnouncementDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    int UnreadCount);

public sealed record CreateAnnouncementRequest(
    string Title,
    string Body,
    bool IsPinned,
    DateTime? ExpiresAtUtc);

public sealed record UpdateAnnouncementRequest(
    string Title,
    string Body,
    bool IsPinned,
    DateTime? ExpiresAtUtc,
    bool RemoveImage);
