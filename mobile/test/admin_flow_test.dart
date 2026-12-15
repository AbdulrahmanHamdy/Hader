import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:hader_mobile/core/location/location_service.dart';
import 'package:hader_mobile/features/admin/data/admin_models.dart';
import 'package:hader_mobile/features/admin/data/admin_repository.dart';
import 'package:hader_mobile/features/admin/presentation/admin_controller.dart';
import 'package:hader_mobile/features/admin/presentation/admin_shell_screen.dart';
import 'package:hader_mobile/features/auth/data/auth_models.dart';
import 'package:hader_mobile/features/employee/data/attendance_models.dart';
import 'package:hader_mobile/features/employee/presentation/employee_controller.dart';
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
    child: const MaterialApp(
      locale: Locale('en'),
      supportedLocales: [Locale('ar'), Locale('en')],
      localizationsDelegates: [
        AppLocalizations.delegate,
        GlobalMaterialLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
      ],
      home: AdminShellScreen(),
    ),
  );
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
}
