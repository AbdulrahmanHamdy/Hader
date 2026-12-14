class AnnouncementItem {
  final String id;
  final String title;
  final String body;
  final bool isPinned;
  final DateTime? expiresAtUtc;
  final bool hasImage;
  final String? imageFileName;
  final String createdByName;
  final DateTime createdAtUtc;
  final DateTime? updatedAtUtc;
  final bool isRead;
  final DateTime? readAtUtc;
  final bool isExpired;

  const AnnouncementItem({
    required this.id,
    required this.title,
    required this.body,
    required this.isPinned,
    this.expiresAtUtc,
    required this.hasImage,
    this.imageFileName,
    required this.createdByName,
    required this.createdAtUtc,
    this.updatedAtUtc,
    required this.isRead,
    this.readAtUtc,
    required this.isExpired,
  });

  AnnouncementItem copyWith({
    bool? isRead,
    DateTime? readAtUtc,
  }) {
    return AnnouncementItem(
      id: id,
      title: title,
      body: body,
      isPinned: isPinned,
      expiresAtUtc: expiresAtUtc,
      hasImage: hasImage,
      imageFileName: imageFileName,
      createdByName: createdByName,
      createdAtUtc: createdAtUtc,
      updatedAtUtc: updatedAtUtc,
      isRead: isRead ?? this.isRead,
      readAtUtc: readAtUtc ?? this.readAtUtc,
      isExpired: isExpired,
    );
  }

  factory AnnouncementItem.fromJson(Map<String, dynamic> json) {
    return AnnouncementItem(
      id: json['id'] as String,
      title: (json['title'] as String?) ?? '',
      body: (json['body'] as String?) ?? '',
      isPinned: (json['isPinned'] as bool?) ?? false,
      expiresAtUtc: json['expiresAtUtc'] != null
          ? DateTime.parse(json['expiresAtUtc'] as String)
          : null,
      hasImage: (json['hasImage'] as bool?) ?? false,
      imageFileName: json['imageFileName'] as String?,
      createdByName: (json['createdByName'] as String?) ?? '',
      createdAtUtc: DateTime.parse(json['createdAtUtc'] as String),
      updatedAtUtc: json['updatedAtUtc'] != null
          ? DateTime.parse(json['updatedAtUtc'] as String)
          : null,
      isRead: (json['isRead'] as bool?) ?? false,
      readAtUtc: json['readAtUtc'] != null
          ? DateTime.parse(json['readAtUtc'] as String)
          : null,
      isExpired: (json['isExpired'] as bool?) ?? false,
    );
  }
}

class AnnouncementsPage {
  final List<AnnouncementItem> items;
  final int page;
  final int pageSize;
  final int totalCount;
  final int totalPages;
  final int unreadCount;

  const AnnouncementsPage({
    required this.items,
    required this.page,
    required this.pageSize,
    required this.totalCount,
    required this.totalPages,
    required this.unreadCount,
  });

  factory AnnouncementsPage.fromJson(Map<String, dynamic> json) {
    final raw = (json['items'] as List<dynamic>? ?? const []);
    return AnnouncementsPage(
      items: raw
          .map((e) => AnnouncementItem.fromJson(e as Map<String, dynamic>))
          .toList(),
      page: (json['page'] as num?)?.toInt() ?? 1,
      pageSize: (json['pageSize'] as num?)?.toInt() ?? 20,
      totalCount: (json['totalCount'] as num?)?.toInt() ?? 0,
      totalPages: (json['totalPages'] as num?)?.toInt() ?? 0,
      unreadCount: (json['unreadCount'] as num?)?.toInt() ?? 0,
    );
  }
}
