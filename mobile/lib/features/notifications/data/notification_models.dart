import 'package:hader_mobile/core/time/company_time.dart';

enum AppNotificationType {
  leaveSubmitted('LeaveSubmitted'),
  leaveReviewed('LeaveReviewed'),
  correctionSubmitted('CorrectionSubmitted'),
  correctionReviewed('CorrectionReviewed'),
  announcementPublished('AnnouncementPublished');

  const AppNotificationType(this.apiValue);
  final String apiValue;

  static AppNotificationType fromApi(String? value) {
    return AppNotificationType.values.firstWhere(
      (t) => t.apiValue.toLowerCase() == (value ?? '').toLowerCase(),
      orElse: () => AppNotificationType.leaveSubmitted,
    );
  }
}

class NotificationItem {
  final String id;
  final AppNotificationType type;
  final String title;
  final String body;
  final String? referenceType;
  final String? referenceId;
  final bool isRead;
  final DateTime? readAtUtc;
  final DateTime createdAtUtc;

  const NotificationItem({
    required this.id,
    required this.type,
    required this.title,
    required this.body,
    this.referenceType,
    this.referenceId,
    required this.isRead,
    this.readAtUtc,
    required this.createdAtUtc,
  });

  NotificationItem copyWith({bool? isRead, DateTime? readAtUtc}) {
    return NotificationItem(
      id: id,
      type: type,
      title: title,
      body: body,
      referenceType: referenceType,
      referenceId: referenceId,
      isRead: isRead ?? this.isRead,
      readAtUtc: readAtUtc ?? this.readAtUtc,
      createdAtUtc: createdAtUtc,
    );
  }

  factory NotificationItem.fromJson(Map<String, dynamic> json) {
    return NotificationItem(
      id: json['id'] as String,
      type: AppNotificationType.fromApi(json['type'] as String?),
      title: (json['title'] as String?) ?? '',
      body: (json['body'] as String?) ?? '',
      referenceType: json['referenceType'] as String?,
      referenceId: json['referenceId'] as String?,
      isRead: (json['isRead'] as bool?) ?? false,
      readAtUtc: CompanyTime.tryParseUtc(json['readAtUtc']),
      createdAtUtc: CompanyTime.parseUtc(json['createdAtUtc'] as String),
    );
  }
}

class NotificationsPage {
  final List<NotificationItem> items;
  final int page;
  final int pageSize;
  final int totalCount;
  final int totalPages;
  final int unreadCount;

  const NotificationsPage({
    required this.items,
    required this.page,
    required this.pageSize,
    required this.totalCount,
    required this.totalPages,
    required this.unreadCount,
  });

  factory NotificationsPage.fromJson(Map<String, dynamic> json) {
    final rawItems = (json['items'] as List<dynamic>? ?? const []);
    return NotificationsPage(
      items: rawItems
          .map((e) => NotificationItem.fromJson(e as Map<String, dynamic>))
          .toList(),
      page: (json['page'] as num?)?.toInt() ?? 1,
      pageSize: (json['pageSize'] as num?)?.toInt() ?? 20,
      totalCount: (json['totalCount'] as num?)?.toInt() ?? 0,
      totalPages: (json['totalPages'] as num?)?.toInt() ?? 0,
      unreadCount: (json['unreadCount'] as num?)?.toInt() ?? 0,
    );
  }
}

class PlannedReminderSlot {
  final int id;
  final DateTime scheduledLocalDateTime;
  final bool isCheckIn;

  const PlannedReminderSlot({
    required this.id,
    required this.scheduledLocalDateTime,
    required this.isCheckIn,
  });
}

class ReminderSchedule {
  final String timeZoneId;
  final String workStartTime;
  final String workEndTime;
  final List<int> weekendDays;
  final List<String> holidayDates;
  final List<String> approvedLeaveDates;

  const ReminderSchedule({
    required this.timeZoneId,
    required this.workStartTime,
    required this.workEndTime,
    required this.weekendDays,
    required this.holidayDates,
    required this.approvedLeaveDates,
  });

  factory ReminderSchedule.fromJson(Map<String, dynamic> json) {
    return ReminderSchedule(
      timeZoneId: (json['timeZoneId'] as String?) ?? 'Africa/Cairo',
      workStartTime: (json['workStartTime'] as String?) ?? '09:00:00',
      workEndTime: (json['workEndTime'] as String?) ?? '17:00:00',
      weekendDays: (json['weekendDays'] as List<dynamic>? ?? const [])
          .map((e) => (e as num).toInt())
          .toList(),
      holidayDates: (json['holidayDates'] as List<dynamic>? ?? const [])
          .map((e) => e.toString())
          .toList(),
      approvedLeaveDates:
          (json['approvedLeaveDates'] as List<dynamic>? ?? const [])
              .map((e) => e.toString())
              .toList(),
    );
  }

  /// Computes future check-in & check-out reminder slots skipping weekends,
  /// holidays, and approved leave dates.
  ///
  /// [nowInCompanyTz] must represent current wall-clock date/time in company timezone.
  /// Note: .NET `DayOfWeek` uses Sunday = 0..Saturday = 6, while Dart uses
  /// Monday = 1..Sunday = 7, so `weekday % 7` aligns Dart to backend weekendDays.
  List<PlannedReminderSlot> computeReminderSlots({
    required DateTime nowInCompanyTz,
    int daysAhead = 14,
  }) {
    final startParts = _parseHourMinute(workStartTime, defaultHour: 9);
    final endParts = _parseHourMinute(workEndTime, defaultHour: 17);
    final weekendSet = weekendDays.toSet();
    final skipDates = {...holidayDates, ...approvedLeaveDates};

    final slots = <PlannedReminderSlot>[];
    final today = DateTime(nowInCompanyTz.year, nowInCompanyTz.month, nowInCompanyTz.day);

    for (var offset = 0; offset < daysAhead; offset++) {
      final day = today.add(Duration(days: offset));
      final dotNetDayOfWeek = day.weekday % 7;
      if (weekendSet.contains(dotNetDayOfWeek)) {
        continue;
      }

      final dateKey = _formatDate(day);
      if (skipDates.contains(dateKey)) {
        continue;
      }

      final checkInAt = DateTime(
        day.year,
        day.month,
        day.day,
        startParts.$1,
        startParts.$2,
      );
      if (checkInAt.isAfter(nowInCompanyTz)) {
        slots.add(PlannedReminderSlot(
          id: 1000 + offset * 2,
          scheduledLocalDateTime: checkInAt,
          isCheckIn: true,
        ));
      }

      final checkOutAt = DateTime(
        day.year,
        day.month,
        day.day,
        endParts.$1,
        endParts.$2,
      );
      if (checkOutAt.isAfter(nowInCompanyTz)) {
        slots.add(PlannedReminderSlot(
          id: 1000 + offset * 2 + 1,
          scheduledLocalDateTime: checkOutAt,
          isCheckIn: false,
        ));
      }
    }

    return slots;
  }

  static (int, int) _parseHourMinute(String raw, {required int defaultHour}) {
    final parts = raw.split(':');
    if (parts.length < 2) return (defaultHour, 0);
    final h = int.tryParse(parts[0]) ?? defaultHour;
    final m = int.tryParse(parts[1]) ?? 0;
    return (h.clamp(0, 23), m.clamp(0, 59));
  }

  static String _formatDate(DateTime d) {
    final y = d.year.toString().padLeft(4, '0');
    final m = d.month.toString().padLeft(2, '0');
    final day = d.day.toString().padLeft(2, '0');
    return '$y-$m-$day';
  }
}
