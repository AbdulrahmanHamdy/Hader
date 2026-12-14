import 'dart:typed_data';
import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/announcements/data/announcement_models.dart';
import 'package:hader_mobile/features/announcements/data/announcement_repository.dart';
import 'package:hader_mobile/features/announcements/presentation/admin_announcements_screen.dart';
import 'package:hader_mobile/features/announcements/presentation/announcement_controller.dart';
import 'package:hader_mobile/features/announcements/presentation/employee_announcements_screen.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class _FakeAnnouncementRepository extends AnnouncementRepository {
  final bool shouldFail;
  final List<AnnouncementItem> items;
  bool markReadCalled = false;
  bool createCalled = false;
  bool deleteCalled = false;

  _FakeAnnouncementRepository({
    this.shouldFail = false,
    this.items = const [],
  }) : super(Dio());

  @override
  Future<AnnouncementsPage> getAnnouncements({
    int page = 1,
    int pageSize = 20,
  }) async {
    if (shouldFail) {
      throw const ApiException(errorCode: 'NO_INTERNET', message: 'Offline');
    }
    return AnnouncementsPage(
      items: items,
      page: 1,
      pageSize: pageSize,
      totalCount: items.length,
      totalPages: 1,
      unreadCount: items.where((i) => !i.isRead).length,
    );
  }

  @override
  Future<AnnouncementItem> markRead(String id) async {
    markReadCalled = true;
    final found = items.firstWhere((a) => a.id == id);
    return found.copyWith(isRead: true, readAtUtc: DateTime.now().toUtc());
  }

  @override
  Future<Uint8List> downloadImageBytes(String id) async => Uint8List(0);

  @override
  Future<AnnouncementsPage> getAdminAnnouncements({
    bool includeExpired = true,
    int page = 1,
    int pageSize = 50,
  }) async {
    return AnnouncementsPage(
      items: items,
      page: 1,
      pageSize: pageSize,
      totalCount: items.length,
      totalPages: 1,
      unreadCount: 0,
    );
  }

  @override
  Future<AnnouncementItem> createAnnouncement({
    required String title,
    required String body,
    required bool isPinned,
    DateTime? expiresAtUtc,
    String? imagePath,
    String? imageFileName,
  }) async {
    createCalled = true;
    return AnnouncementItem(
      id: 'new-1',
      title: title,
      body: body,
      isPinned: isPinned,
      hasImage: false,
      createdByName: 'Admin',
      createdAtUtc: DateTime.now().toUtc(),
      isRead: true,
      isExpired: false,
    );
  }

  @override
  Future<void> deleteAnnouncement(String id) async {
    deleteCalled = true;
  }
}

Widget _wrapAnnouncementsApp(
  Widget child,
  _FakeAnnouncementRepository repo,
) {
  return ProviderScope(
    overrides: [
      announcementRepositoryProvider.overrideWithValue(repo),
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
  testWidgets('EmployeeAnnouncementsScreen renders empty state', (tester) async {
    await tester.pumpWidget(
      _wrapAnnouncementsApp(
        const EmployeeAnnouncementsScreen(),
        _FakeAnnouncementRepository(),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('No announcements available'), findsOneWidget);
  });

  testWidgets('EmployeeAnnouncementsScreen renders error state with retry', (tester) async {
    await tester.pumpWidget(
      _wrapAnnouncementsApp(
        const EmployeeAnnouncementsScreen(),
        _FakeAnnouncementRepository(shouldFail: true),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Re-check'), findsOneWidget);
  });

  testWidgets('EmployeeAnnouncementsScreen renders pinned unread item and marks read', (tester) async {
    final repo = _FakeAnnouncementRepository(
      items: [
        AnnouncementItem(
          id: 'a1',
          title: 'Ramadan Working Hours',
          body: 'Office hours updated for this month.',
          isPinned: true,
          hasImage: false,
          createdByName: 'Admin User',
          createdAtUtc: DateTime.utc(2026, 12, 14, 8, 0),
          isRead: false,
          isExpired: false,
        ),
      ],
    );

    await tester.pumpWidget(
      _wrapAnnouncementsApp(const EmployeeAnnouncementsScreen(), repo),
    );
    await tester.pumpAndSettle();

    expect(find.text('Pinned'), findsOneWidget);
    expect(find.text('Ramadan Working Hours'), findsOneWidget);
    expect(find.text('Mark as read'), findsOneWidget);

    await tester.tap(find.text('Mark as read'));
    await tester.pumpAndSettle();

    expect(repo.markReadCalled, isTrue);
    expect(find.text('Mark as read'), findsNothing);
  });

  testWidgets('AdminAnnouncementsScreen validates form, creates, and deletes announcement', (tester) async {
    final repo = _FakeAnnouncementRepository(
      items: [
        AnnouncementItem(
          id: 'a1',
          title: 'Old Policy',
          body: 'Expired notice',
          isPinned: false,
          hasImage: false,
          createdByName: 'Admin',
          createdAtUtc: DateTime.utc(2026, 12, 1, 8, 0),
          isRead: true,
          isExpired: true,
        ),
      ],
    );

    await tester.pumpWidget(
      _wrapAnnouncementsApp(const AdminAnnouncementsScreen(), repo),
    );
    await tester.pumpAndSettle();

    expect(find.text('Expired'), findsOneWidget);

    // Open create dialog & validate required fields
    await tester.tap(find.text('New Announcement'));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Publish'));
    await tester.pumpAndSettle();
    expect(repo.createCalled, isFalse);

    await tester.enterText(
      find.widgetWithText(TextFormField, 'Title'),
      'Townhall Meeting',
    );
    await tester.enterText(
      find.widgetWithText(TextFormField, 'Message'),
      'Tomorrow at 10 AM in main hall.',
    );
    await tester.tap(find.text('Publish'));
    await tester.pumpAndSettle();
    expect(repo.createCalled, isTrue);

    // Test delete flow
    await tester.tap(find.byIcon(Icons.delete_outline).first);
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Delete'));
    await tester.pumpAndSettle();
    expect(repo.deleteCalled, isTrue);
  });
}
