import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/employee/data/attendance_models.dart';
import 'package:hader_mobile/features/leave/data/leave_models.dart';
import 'package:hader_mobile/features/leave/data/leave_repository.dart';
import 'package:hader_mobile/features/leave/presentation/admin_leave_screen.dart';
import 'package:hader_mobile/features/leave/presentation/employee_leave_tab.dart';
import 'package:hader_mobile/features/leave/presentation/leave_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class _FakeLeaveRepository extends LeaveRepository {
  final bool shouldFail;
  final List<LeaveRequestItem> items;
  bool approvedCalled = false;

  _FakeLeaveRepository({
    this.shouldFail = false,
    this.items = const [],
  }) : super(Dio());

  @override
  Future<LeaveBalance> getMyBalance({int? year}) async {
    if (shouldFail) {
      throw const ApiException(errorCode: 'NO_INTERNET', message: 'Offline');
    }
    return const LeaveBalance(
      userId: 'u1',
      employeeName: 'Laila',
      employeeEmail: 'laila@hader.test',
      year: 2026,
      annualTotalDays: 21,
      annualUsedDays: 3,
      annualRemainingDays: 18,
      sickTotalDays: 7,
      sickUsedDays: 0,
      sickRemainingDays: 7,
    );
  }

  @override
  Future<PagedResult<LeaveRequestItem>> getMyRequests({
    RequestStatus? status,
    int page = 1,
    int pageSize = 20,
  }) async {
    if (shouldFail) {
      throw const ApiException(errorCode: 'NO_INTERNET', message: 'Offline');
    }
    return PagedResult(
      items: items,
      page: 1,
      pageSize: 20,
      totalCount: items.length,
      totalPages: 1,
    );
  }

  @override
  Future<PagedResult<LeaveRequestItem>> getAdminRequests({
    String? employeeId,
    RequestStatus? status,
    LeaveType? type,
    int page = 1,
    int pageSize = 20,
  }) async {
    return PagedResult(
      items: items,
      page: 1,
      pageSize: 20,
      totalCount: items.length,
      totalPages: 1,
    );
  }

  @override
  Future<PagedResult<LeaveBalance>> getAdminBalances({
    int? year,
    int page = 1,
    int pageSize = 50,
  }) async {
    return PagedResult(
      items: [await getMyBalance()],
      page: 1,
      pageSize: 50,
      totalCount: 1,
      totalPages: 1,
    );
  }

  @override
  Future<LeaveRequestItem> approveRequest(String id) async {
    approvedCalled = true;
    return items.first;
  }
}

Widget _wrapLeaveApp(Widget child, _FakeLeaveRepository repo) {
  return ProviderScope(
    overrides: [
      leaveRepositoryProvider.overrideWithValue(repo),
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
  testWidgets('EmployeeLeaveTab renders empty state when no requests exist',
      (tester) async {
    await tester.pumpWidget(
      _wrapLeaveApp(
        const Scaffold(body: EmployeeLeaveTab()),
        _FakeLeaveRepository(),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('18 / 21 days left'), findsOneWidget);
    expect(find.text('No leave or permission requests found'), findsOneWidget);
  });

  testWidgets('EmployeeLeaveTab renders error state with retry button',
      (tester) async {
    await tester.pumpWidget(
      _wrapLeaveApp(
        const Scaffold(body: EmployeeLeaveTab()),
        _FakeLeaveRepository(shouldFail: true),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('No internet connection. Check your network.'),
        findsOneWidget);
    expect(find.text('Re-check'), findsOneWidget);
  });

  testWidgets('AdminLeaveScreen validates rejection reason and approves request',
      (tester) async {
    final pendingReq = LeaveRequestItem(
      id: 'req-1',
      userId: 'u1',
      employeeName: 'Laila',
      employeeEmail: 'laila@hader.test',
      type: LeaveType.annualLeave,
      status: RequestStatus.pending,
      startDate: '2026-12-20',
      endDate: '2026-12-21',
      deductedDays: 2,
      reason: 'Vacation',
      hasAttachment: false,
      createdAtUtc: DateTime.utc(2026, 12, 14),
    );
    final repo = _FakeLeaveRepository(items: [pendingReq]);

    await tester.pumpWidget(_wrapLeaveApp(const AdminLeaveScreen(), repo));
    await tester.pumpAndSettle();

    // Open Reject dialog and verify empty reason is rejected
    await tester.tap(find.text('Reject'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Reject'));
    await tester.pump();
    expect(find.text('This field is required'), findsOneWidget);

    await tester.tap(find.text('Cancel'));
    await tester.pumpAndSettle();

    // Approve
    await tester.tap(find.text('Approve'));
    await tester.pumpAndSettle();
    expect(repo.approvedCalled, isTrue);
  });
}
