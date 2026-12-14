import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/corrections/data/correction_models.dart';
import 'package:hader_mobile/features/corrections/data/correction_repository.dart';
import 'package:hader_mobile/features/corrections/presentation/admin_corrections_screen.dart';
import 'package:hader_mobile/features/corrections/presentation/correction_controller.dart';
import 'package:hader_mobile/features/corrections/presentation/employee_corrections_screen.dart';
import 'package:hader_mobile/features/employee/data/attendance_models.dart';
import 'package:hader_mobile/features/leave/data/leave_models.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class _FakeCorrectionRepository extends CorrectionRepository {
  final bool shouldFail;
  final List<CorrectionRequestItem> items;
  bool approvedCalled = false;

  _FakeCorrectionRepository({
    this.shouldFail = false,
    this.items = const [],
  }) : super(Dio());

  @override
  Future<PagedResult<CorrectionRequestItem>> getMyRequests({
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
  Future<PagedResult<CorrectionRequestItem>> getAdminRequests({
    String? employeeId,
    RequestStatus? status,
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
  Future<CorrectionRequestItem> approveRequest(String id) async {
    approvedCalled = true;
    return items.first;
  }
}

Widget _wrapCorrectionApp(Widget child, _FakeCorrectionRepository repo) {
  return ProviderScope(
    overrides: [
      correctionRepositoryProvider.overrideWithValue(repo),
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
  testWidgets('EmployeeCorrectionsScreen renders empty state', (tester) async {
    await tester.pumpWidget(
      _wrapCorrectionApp(
        const EmployeeCorrectionsScreen(),
        _FakeCorrectionRepository(),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text('No attendance correction requests found'), findsOneWidget);
  });

  testWidgets('EmployeeCorrectionsScreen renders error state', (tester) async {
    await tester.pumpWidget(
      _wrapCorrectionApp(
        const EmployeeCorrectionsScreen(),
        _FakeCorrectionRepository(shouldFail: true),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text('No internet connection. Check your network.'),
        findsOneWidget);
  });

  testWidgets(
      'AdminCorrectionsScreen displays side-by-side times and approves/validates reject',
      (tester) async {
    final req = CorrectionRequestItem(
      id: 'c-1',
      userId: 'u-1',
      employeeName: 'Tarek Sami',
      employeeEmail: 'tarek@hader.test',
      workDate: '2026-12-10',
      originalCheckInUtc: DateTime.utc(2026, 12, 10, 7, 30),
      originalCheckOutUtc: null,
      proposedCheckInUtc: DateTime.utc(2026, 12, 10, 7, 0),
      proposedCheckOutUtc: DateTime.utc(2026, 12, 10, 15, 0),
      reason: 'Forgot to check out',
      status: RequestStatus.pending,
      createdAtUtc: DateTime.utc(2026, 12, 11),
    );
    final repo = _FakeCorrectionRepository(items: [req]);

    await tester.pumpWidget(
      _wrapCorrectionApp(const AdminCorrectionsScreen(), repo),
    );
    await tester.pumpAndSettle();

    expect(find.text('Original'), findsOneWidget);
    expect(find.text('Proposed'), findsOneWidget);
    expect(find.text('Forgot to check out'), findsOneWidget);

    await tester.tap(find.text('Reject'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Reject'));
    await tester.pump();
    expect(find.text('This field is required'), findsOneWidget);

    await tester.tap(find.text('Cancel'));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Approve'));
    await tester.pumpAndSettle();
    expect(repo.approvedCalled, isTrue);
  });
}
