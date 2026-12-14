import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/core/security/secure_storage_service.dart';
import 'package:hader_mobile/core/settings/app_preferences_provider.dart';
import 'package:hader_mobile/features/notifications/data/notification_models.dart';
import 'package:hader_mobile/features/notifications/data/notification_repository.dart';
import 'package:hader_mobile/features/notifications/presentation/notification_controller.dart';
import 'package:hader_mobile/features/notifications/presentation/notifications_screen.dart';
import 'package:hader_mobile/features/notifications/services/firebase_push_service.dart';
import 'package:hader_mobile/features/notifications/services/local_reminder_service.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class _InMemorySecureStorage extends SecureStorageService {
  bool remindersEnabled = true;

  @override
  Future<bool> readRemindersEnabled() async => remindersEnabled;

  @override
  Future<void> saveRemindersEnabled(bool enabled) async {
    remindersEnabled = enabled;
  }
}

class _FakeNotificationRepository extends NotificationRepository {
  final bool shouldFail;
  final List<NotificationItem> items;
  bool markReadCalled = false;
  bool markAllReadCalled = false;

  _FakeNotificationRepository({
    this.shouldFail = false,
    this.items = const [],
  }) : super(Dio());

  @override
  Future<NotificationsPage> getNotifications({
    bool? unreadOnly,
    int page = 1,
    int pageSize = 20,
  }) async {
    if (shouldFail) {
      throw const ApiException(errorCode: 'NO_INTERNET', message: 'Offline');
    }
    final unread = items.where((i) => !i.isRead).length;
    return NotificationsPage(
      items: items,
      page: 1,
      pageSize: pageSize,
      totalCount: items.length,
      totalPages: 1,
      unreadCount: unread,
    );
  }

  @override
  Future<NotificationItem> markRead(String id) async {
    markReadCalled = true;
    final found = items.firstWhere((n) => n.id == id);
    return found.copyWith(isRead: true, readAtUtc: DateTime.now().toUtc());
  }

  @override
  Future<int> markAllRead() async {
    markAllReadCalled = true;
    return items.where((i) => !i.isRead).length;
  }
}

class _NoopLocalReminderService extends LocalReminderService {
  @override
  Future<void> initialize() async {}

  @override
  Future<void> requestPermissions() async {}

  @override
  Future<void> cancelAll() async {}
}

class _NoopFirebasePushService extends FirebasePushService {
  @override
  Future<bool> initializeSafely() async => false;

  @override
  Future<String?> getFcmToken({bool requestPermission = false}) async => null;
}

Widget _wrapNotificationsApp(
  _FakeNotificationRepository repo, {
  Widget child = const NotificationsScreen(),
}) {
  return ProviderScope(
    overrides: [
      secureStorageProvider.overrideWithValue(_InMemorySecureStorage()),
      notificationRepositoryProvider.overrideWithValue(repo),
      localReminderServiceProvider.overrideWithValue(_NoopLocalReminderService()),
      firebasePushServiceProvider.overrideWithValue(_NoopFirebasePushService()),
    ],
    child: MaterialApp(
      locale: const Locale('en'),
      supportedLocales: const [Locale('ar'), Locale('en')],
      localizationsDelegates: const [
        AppLocalizations.delegate,
        GlobalMaterialLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
      ],
      home: child,
    ),
  );
}

void main() {
  test('ReminderSchedule skips weekends, holidays, approved leaves, and past slots', () {
    // 2026-12-14 is Monday; now = 10:30 (past 09:00 start, before 17:00 end)
    // 2026-12-15 Tue -> approved leave (skip)
    // 2026-12-16 Wed -> holiday (skip)
    // 2026-12-17 Thu -> normal working day (2 slots)
    // 2026-12-18 Fri (weekend 5) -> skip
    // 2026-12-19 Sat (weekend 6) -> skip
    const schedule = ReminderSchedule(
      timeZoneId: 'Africa/Cairo',
      workStartTime: '09:00:00',
      workEndTime: '17:00:00',
      weekendDays: [5, 6],
      holidayDates: ['2026-12-16'],
      approvedLeaveDates: ['2026-12-15'],
    );

    final slots = schedule.computeReminderSlots(
      nowInCompanyTz: DateTime(2026, 12, 14, 10, 30),
      daysAhead: 6, // Mon 14 .. Sat 19
    );

    expect(slots.length, 3);
    expect(slots[0].isCheckIn, isFalse);
    expect(slots[0].scheduledLocalDateTime, DateTime(2026, 12, 14, 17, 0));
    expect(slots[1].isCheckIn, isTrue);
    expect(slots[1].scheduledLocalDateTime, DateTime(2026, 12, 17, 9, 0));
    expect(slots[2].isCheckIn, isFalse);
    expect(slots[2].scheduledLocalDateTime, DateTime(2026, 12, 17, 17, 0));
  });

  testWidgets('NotificationsScreen renders empty state', (tester) async {
    await tester.pumpWidget(
      _wrapNotificationsApp(_FakeNotificationRepository()),
    );
    await tester.pumpAndSettle();

    expect(find.text('No notifications yet'), findsOneWidget);
  });

  testWidgets('NotificationsScreen renders error state with retry button', (tester) async {
    await tester.pumpWidget(
      _wrapNotificationsApp(_FakeNotificationRepository(shouldFail: true)),
    );
    await tester.pumpAndSettle();

    expect(find.text('Re-check'), findsOneWidget);
  });

  testWidgets('NotificationsScreen renders items and supports mark read & mark all read', (tester) async {
    final repo = _FakeNotificationRepository(
      items: [
        NotificationItem(
          id: 'n1',
          type: AppNotificationType.leaveReviewed,
          title: 'Leave Request Approved',
          body: 'Your leave request has been approved.',
          isRead: false,
          createdAtUtc: DateTime.utc(2026, 12, 14, 7, 0),
        ),
        NotificationItem(
          id: 'n2',
          type: AppNotificationType.correctionReviewed,
          title: 'Correction Request Updated',
          body: 'Your attendance correction request has been reviewed.',
          isRead: false,
          createdAtUtc: DateTime.utc(2026, 12, 14, 8, 0),
        ),
      ],
    );

    await tester.pumpWidget(_wrapNotificationsApp(repo));
    await tester.pumpAndSettle();

    expect(find.text('Leave Request Approved'), findsOneWidget);
    expect(find.text('Mark all read'), findsOneWidget);

    await tester.tap(find.text('Leave Request Approved'));
    await tester.pumpAndSettle();
    expect(repo.markReadCalled, isTrue);

    await tester.tap(find.text('Mark all read'));
    await tester.pumpAndSettle();
    expect(repo.markAllReadCalled, isTrue);
    expect(find.text('Mark all read'), findsNothing);
  });
}
