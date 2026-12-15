import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:hader_mobile/core/location/location_service.dart';
import 'package:hader_mobile/core/theme/app_theme.dart';
import 'package:hader_mobile/features/admin/data/admin_models.dart';
import 'package:hader_mobile/features/admin/data/admin_repository.dart';
import 'package:hader_mobile/features/admin/presentation/admin_controller.dart';
import 'package:hader_mobile/features/admin/presentation/admin_shell_screen.dart';
import 'package:hader_mobile/features/admin/presentation/tabs/admin_requests_tab.dart';
import 'package:hader_mobile/features/auth/data/auth_models.dart';
import 'package:hader_mobile/features/corrections/data/correction_models.dart';
import 'package:hader_mobile/features/corrections/data/correction_repository.dart';
import 'package:hader_mobile/features/corrections/presentation/correction_controller.dart';
import 'package:hader_mobile/features/employee/data/attendance_models.dart';
import 'package:hader_mobile/features/employee/presentation/employee_controller.dart';
import 'package:hader_mobile/features/leave/data/leave_models.dart';
import 'package:hader_mobile/features/leave/data/leave_repository.dart';
import 'package:hader_mobile/features/leave/presentation/leave_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class _FakeAdminRepo extends AdminRepository {
  double? savedLat;
  double? savedLng;
  String? upsertedUserId;
  String? upsertedReason;

  _FakeAdminRepo() : super(Dio());

  @override
  Future<DashboardStats> getDashboard() async {
    return const DashboardStats(
      workDate: '2026-12-13',
      totalActiveEmployees: 12,
      presentCount: 9,
      lateCount: 2,
      absentCount: 3,
      checkedOutCount: 4,
      missingCheckOutPreviousDaysCount: 1,
    );
  }

  @override
  Future<PagedResult<EmployeeListItem>> getEmployees({
    String? search,
    bool? isActive,
    int page = 1,
    int pageSize = 20,
  }) async {
    return PagedResult(
      items: [
        EmployeeListItem(
          id: 'e1',
          fullName: 'Sara Ahmed',
          email: 'sara@hader.test',
          role: UserRole.employee,
          isActive: true,
          mustChangePassword: false,
          hasActiveDevice: true,
          createdAtUtc: DateTime.utc(2026, 12, 1),
        ),
      ],
      page: 1,
      pageSize: 20,
      totalCount: 1,
      totalPages: 1,
    );
  }

  @override
  Future<CompanySettingsModel> getSettings() async {
    return CompanySettingsModel(
      companyName: 'Hader Co',
      officeLatitude: 30.044420,
      officeLongitude: 31.235712,
      allowedRadiusMeters: 100,
      maxAccuracyMeters: 50,
      workStartTime: '09:00:00',
      workEndTime: '17:00:00',
      lateGraceMinutes: 15,
      weekendDays: const [5, 6],
      timeZoneId: 'Africa/Cairo',
      updatedAtUtc: DateTime.utc(2026, 12, 13),
    );
  }

  @override
  Future<CompanySettingsModel> updateSettings({
    required String companyName,
    required double officeLatitude,
    required double officeLongitude,
    required int allowedRadiusMeters,
    required int maxAccuracyMeters,
    required String workStartTime,
    required String workEndTime,
    required int lateGraceMinutes,
    required List<int> weekendDays,
    required String timeZoneId,
    int correctionMaxDaysBack = 7,
  }) async {
    savedLat = officeLatitude;
    savedLng = officeLongitude;
    return CompanySettingsModel(
      companyName: companyName,
      officeLatitude: officeLatitude,
      officeLongitude: officeLongitude,
      allowedRadiusMeters: allowedRadiusMeters,
      maxAccuracyMeters: maxAccuracyMeters,
      workStartTime: workStartTime,
      workEndTime: workEndTime,
      lateGraceMinutes: lateGraceMinutes,
      weekendDays: weekendDays,
      timeZoneId: timeZoneId,
      updatedAtUtc: DateTime.utc(2026, 12, 13),
    );
  }

  @override
  Future<List<HolidayItem>> getHolidays({int? year}) async => const [];

  @override
  Future<PagedResult<AttendanceAdminItem>> getAttendance({
    String? employeeId,
    String? from,
    String? to,
    bool missingCheckOutOnly = false,
    int page = 1,
    int pageSize = 20,
  }) async {
    return const PagedResult(
      items: [],
      page: 1,
      pageSize: 20,
      totalCount: 0,
      totalPages: 1,
    );
  }

  @override
  Future<AttendanceDetail> manualUpsertAttendance({
    required String userId,
    required String workDate,
    DateTime? checkInUtc,
    DateTime? checkOutUtc,
    required String reason,
  }) async {
    upsertedUserId = userId;
    upsertedReason = reason;
    return AttendanceDetail(
      id: 'att-new',
      userId: userId,
      employeeName: 'Sara Ahmed',
      employeeEmail: 'sara@hader.test',
      workDate: workDate,
      lateMinutes: 0,
      isManuallyEdited: true,
      manualEditReason: reason,
      isMissingCheckOut: false,
    );
  }
}

class _FakeAdminLocation extends LocationService {
  @override
  Future<LocationReadResult> readCurrentLocation() async {
    return LocationReadResult.ok(
      const LocationSnapshot(
        latitude: 30.123456,
        longitude: 31.654321,
        accuracyMeters: 8,
        isMocked: false,
      ),
    );
  }
}

Widget _buildAdminApp(_FakeAdminRepo repo) {
  return ProviderScope(
    overrides: [
      adminRepositoryProvider.overrideWithValue(repo),
      locationServiceProvider.overrideWithValue(_FakeAdminLocation()),
    ],
    child: MaterialApp(
      theme: AppTheme.light(),
      locale: const Locale('en'),
      supportedLocales: const [Locale('ar'), Locale('en')],
      localizationsDelegates: const [
        AppLocalizations.delegate,
        GlobalMaterialLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
      ],
      home: const AdminShellScreen(),
    ),
  );
}

class _FakeLeaveRepo extends LeaveRepository {
  String? approvedId;
  String? rejectedId;
  String? rejectedReason;

  _FakeLeaveRepo() : super(Dio());

  @override
  Future<PagedResult<LeaveRequestItem>> getAdminRequests({
    String? employeeId,
    RequestStatus? status,
    LeaveType? type,
    int page = 1,
    int pageSize = 20,
  }) async {
    return PagedResult(
      items: [
        LeaveRequestItem(
          id: 'leave-1',
          userId: 'e1',
          employeeName: 'Abdulrahman',
          employeeEmail: 'abdo@hader.test',
          type: LeaveType.lateArrivalPermission,
          status: RequestStatus.pending,
          startDate: '2026-12-15',
          endDate: '2026-12-15',
          permissionMinutes: 60,
          deductedDays: 0,
          reason: 'Traffic delay',
          hasAttachment: false,
          createdAtUtc: DateTime.utc(2026, 12, 15, 7, 0),
        ),
      ],
      page: 1,
      pageSize: 20,
      totalCount: 1,
      totalPages: 1,
    );
  }

  @override
  Future<PagedResult<LeaveBalance>> getAdminBalances({
    int? year,
    int page = 1,
    int pageSize = 50,
  }) async {
    return const PagedResult(
      items: [],
      page: 1,
      pageSize: 50,
      totalCount: 0,
      totalPages: 1,
    );
  }

  @override
  Future<LeaveRequestItem> approveRequest(String id) async {
    approvedId = id;
    return LeaveRequestItem(
      id: id,
      userId: 'e1',
      employeeName: 'Abdulrahman',
      employeeEmail: 'abdo@hader.test',
      type: LeaveType.lateArrivalPermission,
      status: RequestStatus.approved,
      startDate: '2026-12-15',
      endDate: '2026-12-15',
      permissionMinutes: 60,
      deductedDays: 0,
      reason: 'Traffic delay',
      hasAttachment: false,
      createdAtUtc: DateTime.utc(2026, 12, 15, 7, 0),
    );
  }

  @override
  Future<LeaveRequestItem> rejectRequest(String id, String reason) async {
    rejectedId = id;
    rejectedReason = reason;
    return LeaveRequestItem(
      id: id,
      userId: 'e1',
      employeeName: 'Abdulrahman',
      employeeEmail: 'abdo@hader.test',
      type: LeaveType.lateArrivalPermission,
      status: RequestStatus.rejected,
      startDate: '2026-12-15',
      endDate: '2026-12-15',
      permissionMinutes: 60,
      deductedDays: 0,
      reason: 'Traffic delay',
      hasAttachment: false,
      rejectionReason: reason,
      createdAtUtc: DateTime.utc(2026, 12, 15, 7, 0),
    );
  }
}

class _FakeCorrectionRepo extends CorrectionRepository {
  String? approvedId;
  String? rejectedId;
  String? rejectedReason;

  _FakeCorrectionRepo() : super(Dio());

  @override
  Future<PagedResult<CorrectionRequestItem>> getAdminRequests({
    String? employeeId,
    RequestStatus? status,
    int page = 1,
    int pageSize = 20,
  }) async {
    return PagedResult(
      items: [
        CorrectionRequestItem(
          id: 'corr-1',
          userId: 'e1',
          employeeName: 'Abdulrahman',
          employeeEmail: 'abdo@hader.test',
          workDate: '2026-12-15',
          originalCheckInUtc: DateTime.utc(2026, 12, 15, 12, 27),
          proposedCheckInUtc: DateTime.utc(2026, 12, 15, 5, 0),
          reason: 'Forgot to check in on arrival',
          status: RequestStatus.pending,
          createdAtUtc: DateTime.utc(2026, 12, 15, 12, 30),
        ),
      ],
      page: 1,
      pageSize: 20,
      totalCount: 1,
      totalPages: 1,
    );
  }

  @override
  Future<CorrectionRequestItem> approveRequest(String id) async {
    approvedId = id;
    return CorrectionRequestItem(
      id: id,
      userId: 'e1',
      employeeName: 'Abdulrahman',
      employeeEmail: 'abdo@hader.test',
      workDate: '2026-12-15',
      originalCheckInUtc: DateTime.utc(2026, 12, 15, 12, 27),
      proposedCheckInUtc: DateTime.utc(2026, 12, 15, 5, 0),
      reason: 'Forgot to check in on arrival',
      status: RequestStatus.approved,
      createdAtUtc: DateTime.utc(2026, 12, 15, 12, 30),
    );
  }

  @override
  Future<CorrectionRequestItem> rejectRequest(String id, String reason) async {
    rejectedId = id;
    rejectedReason = reason;
    return CorrectionRequestItem(
      id: id,
      userId: 'e1',
      employeeName: 'Abdulrahman',
      employeeEmail: 'abdo@hader.test',
      workDate: '2026-12-15',
      originalCheckInUtc: DateTime.utc(2026, 12, 15, 12, 27),
      proposedCheckInUtc: DateTime.utc(2026, 12, 15, 5, 0),
      reason: 'Forgot to check in on arrival',
      status: RequestStatus.rejected,
      rejectionReason: reason,
      createdAtUtc: DateTime.utc(2026, 12, 15, 12, 30),
    );
  }
}

void main() {
  testWidgets('Admin dashboard displays KPI counts and navigates to map picker',
      (tester) async {
    final repo = _FakeAdminRepo();
    await tester.pumpWidget(_buildAdminApp(repo));
    await tester.pumpAndSettle();

    expect(find.text('Present Today'), findsOneWidget);
    expect(find.text('9'), findsOneWidget);
    expect(find.text('Late Today'), findsOneWidget);
    expect(find.text('2'), findsOneWidget);
    expect(find.text('Absent Today'), findsOneWidget);
    expect(find.text('3'), findsOneWidget);

    // Navigate to Settings tab and verify map picker & current location button
    await tester.tap(find.text('Settings'));
    await tester.pumpAndSettle();

    expect(find.byType(FlutterMap), findsOneWidget);
    expect(find.text('Use My Current Location'), findsOneWidget);

    await tester.tap(find.text('Use My Current Location'));
    await tester.pumpAndSettle();

    expect(find.text('30.123456'), findsOneWidget);
    expect(find.text('31.654321'), findsOneWidget);

    // Navigate to Attendance tab and submit Add / Correct Attendance
    await tester.tap(find.text('Attendance'));
    await tester.pumpAndSettle();

    expect(find.text('Add / Correct'), findsOneWidget);
    await tester.tap(find.text('Add / Correct'));
    await tester.pumpAndSettle();

    await tester.enterText(
      find.widgetWithText(TextFormField, 'Reason (mandatory)'),
      'Employee forgot phone at home',
    );
    await tester.tap(find.widgetWithText(FilledButton, 'Save'));
    await tester.pumpAndSettle();

    expect(repo.upsertedUserId, 'e1');
    expect(repo.upsertedReason, 'Employee forgot phone at home');
  });

  testWidgets(
      'Admin Requests tab renders Approve and Reject buttons cleanly under AppTheme',
      (tester) async {
    final leaveRepo = _FakeLeaveRepo();
    final corrRepo = _FakeCorrectionRepo();

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          leaveRepositoryProvider.overrideWithValue(leaveRepo),
          correctionRepositoryProvider.overrideWithValue(corrRepo),
        ],
        child: MaterialApp(
          theme: AppTheme.light(),
          locale: const Locale('en'),
          supportedLocales: const [Locale('ar'), Locale('en')],
          localizationsDelegates: const [
            AppLocalizations.delegate,
            GlobalMaterialLocalizations.delegate,
            GlobalWidgetsLocalizations.delegate,
            GlobalCupertinoLocalizations.delegate,
          ],
          home: const Scaffold(body: AdminRequestsTab()),
        ),
      ),
    );
    await tester.pumpAndSettle();

    // Verify Leave & Permission request renders Approve and Reject buttons
    expect(find.text('Traffic delay'), findsOneWidget);
    expect(find.text('Approve'), findsOneWidget);
    expect(find.text('Reject'), findsOneWidget);

    await tester.tap(find.text('Approve'));
    await tester.pumpAndSettle();
    expect(leaveRepo.approvedId, 'leave-1');

    // Switch to Attendance Corrections tab and verify Approve and Reject buttons
    await tester.tap(find.text('Attendance Corrections'));
    await tester.pumpAndSettle();

    expect(find.text('Forgot to check in on arrival'), findsOneWidget);
    expect(find.text('Approve'), findsOneWidget);
    expect(find.text('Reject'), findsOneWidget);

    await tester.tap(find.text('Reject'));
    await tester.pumpAndSettle();

    await tester.enterText(
      find.widgetWithText(TextFormField, 'Rejection Reason (mandatory)'),
      'Not supported by security gate log',
    );
    await tester.tap(find.widgetWithText(FilledButton, 'Reject'));
    await tester.pumpAndSettle();

    expect(corrRepo.rejectedId, 'corr-1');
    expect(corrRepo.rejectedReason, 'Not supported by security gate log');
  });
}
