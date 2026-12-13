import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:hader_mobile/core/location/location_service.dart';
import 'package:hader_mobile/core/security/biometric_crypto_service.dart';
import 'package:hader_mobile/core/settings/app_preferences_provider.dart';
import 'package:hader_mobile/features/employee/data/attendance_models.dart';
import 'package:hader_mobile/features/employee/data/attendance_repository.dart';
import 'package:hader_mobile/features/employee/presentation/employee_controller.dart';
import 'package:hader_mobile/features/employee/presentation/employee_shell_screen.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class _FakeAttendanceRepo extends AttendanceRepository {
  _FakeAttendanceRepo() : super(Dio());

  @override
  Future<AttendanceStatus> getStatus() async {
    return AttendanceStatus(
      serverTimeUtc: DateTime.utc(2026, 12, 13, 7, 0),
      timeZoneId: 'Africa/Cairo',
      workDate: '2026-12-13',
      isHoliday: false,
      isWeekend: false,
      office: const OfficeGeofence(
        companyName: 'Hader',
        latitude: 30.044420,
        longitude: 31.235712,
        allowedRadiusMeters: 100,
        maxAccuracyMeters: 50,
        workStartTime: '09:00:00',
        workEndTime: '17:00:00',
        lateGraceMinutes: 15,
        timeZoneId: 'Africa/Cairo',
      ),
      today: null,
    );
  }

  @override
  Future<MonthlySummary> getMySummary({
    required int year,
    required int month,
  }) async {
    return MonthlySummary(
      year: year,
      month: month,
      expectedWorkingDays: 10,
      presentDays: 8,
      absentDays: 2,
      lateMinutes: 15,
      workedMinutes: 3840,
      missingCheckOutDays: 0,
    );
  }

  @override
  Future<PagedResult<AttendanceRecord>> getMyHistory({
    String? fromDate,
    String? toDate,
    int page = 1,
    int pageSize = 20,
  }) async {
    return const PagedResult(
      items: [
        AttendanceRecord(
          id: '1',
          workDate: '2026-12-10',
          lateMinutes: 0,
          workedMinutes: 480,
          isManuallyEdited: false,
          isMissingCheckOut: false,
        ),
      ],
      page: 1,
      pageSize: 20,
      totalCount: 1,
      totalPages: 1,
    );
  }
}

class _FakeLocationService extends LocationService {
  final LocationSnapshot snapshot;

  _FakeLocationService(this.snapshot);

  @override
  Future<LocationReadResult> readCurrentLocation() async =>
      LocationReadResult.ok(snapshot);
}

class _FakeBioCrypto extends BiometricCryptoService {}

Widget _buildEmployeeApp({
  required _FakeAttendanceRepo repo,
  required _FakeLocationService location,
}) {
  return ProviderScope(
    overrides: [
      attendanceRepositoryProvider.overrideWithValue(repo),
      locationServiceProvider.overrideWithValue(location),
      biometricCryptoProvider.overrideWithValue(_FakeBioCrypto()),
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
      home: EmployeeShellScreen(),
    ),
  );
}

void main() {
  test('previewHaversineMeters computes expected distances', () {
    expect(
      LocationService.previewHaversineMeters(
        30.044420,
        31.235712,
        30.044420,
        31.235712,
      ),
      0,
    );

    final outside = LocationService.previewHaversineMeters(
      30.044420,
      31.235712,
      30.050000,
      31.235712,
    );
    expect(outside, greaterThan(500));
  });

  testWidgets(
      'Outside office disables Check In/Out with message while history stays accessible',
      (tester) async {
    await tester.pumpWidget(
      _buildEmployeeApp(
        repo: _FakeAttendanceRepo(),
        location: _FakeLocationService(
          const LocationSnapshot(
            latitude: 30.050000,
            longitude: 31.235712,
            accuracyMeters: 10,
            isMocked: false,
          ),
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.textContaining('You are outside the office'), findsOneWidget);

    final checkInBtn = tester.widget<FilledButton>(
      find.widgetWithText(FilledButton, 'Check In'),
    );
    expect(checkInBtn.onPressed, isNull);

    // Switch to History tab
    await tester.tap(find.text('History'));
    await tester.pumpAndSettle();
    expect(find.text('2026-12-10'), findsOneWidget);
    expect(find.text('8/10'), findsOneWidget);
  });

  testWidgets('Inside office enables Check In when not checked in yet',
      (tester) async {
    await tester.pumpWidget(
      _buildEmployeeApp(
        repo: _FakeAttendanceRepo(),
        location: _FakeLocationService(
          const LocationSnapshot(
            latitude: 30.044450,
            longitude: 31.235712,
            accuracyMeters: 10,
            isMocked: false,
          ),
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.textContaining('Inside office range'), findsOneWidget);
    final checkInBtn = tester.widget<FilledButton>(
      find.widgetWithText(FilledButton, 'Check In'),
    );
    expect(checkInBtn.onPressed, isNotNull);
  });
}
