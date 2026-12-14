import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/employee/data/attendance_models.dart';
import 'package:hader_mobile/features/payroll/data/payroll_models.dart';
import 'package:hader_mobile/features/payroll/data/payroll_repository.dart';
import 'package:hader_mobile/features/payroll/presentation/admin_payroll_screen.dart';
import 'package:hader_mobile/features/payroll/presentation/employee_payslips_screen.dart';
import 'package:hader_mobile/features/payroll/presentation/payroll_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class _FakePayrollRepository extends PayrollRepository {
  final bool shouldFail;
  final List<PayrollItem> myPayslips;
  PayrollRun? currentRun;
  bool adjustCalled = false;
  bool lockCalled = false;
  bool updateRulesCalled = false;

  _FakePayrollRepository({
    this.shouldFail = false,
    this.myPayslips = const [],
    this.currentRun,
  }) : super(Dio());

  @override
  Future<List<PayrollItem>> getMyPayslips() async {
    if (shouldFail) {
      throw const ApiException(errorCode: 'NO_INTERNET', message: 'Offline');
    }
    return myPayslips;
  }

  @override
  Future<PayrollRule> getRules() async => PayrollRule(
        dailyDivisor: 30,
        standardDailyHours: 8,
        lateDeductionMode: LateDeductionMode.perMinuteProportional,
        lateDeductionValue: 1,
        absenceDeductionFactor: 1,
        unpaidLeaveDeductionFactor: 1,
        overtimeThresholdMinutes: 30,
        overtimeRateMultiplier: 1.5,
        updatedAtUtc: DateTime.utc(2026, 12, 1),
      );

  @override
  Future<PayrollRule> updateRules(PayrollRule rule) async {
    updateRulesCalled = true;
    return rule;
  }

  @override
  Future<PagedResult<SalaryProfileItem>> getSalaries({
    int page = 1,
    int pageSize = 50,
  }) async {
    return PagedResult(
      items: const [
        SalaryProfileItem(
          userId: 'u1',
          employeeName: 'Ziad Khaled',
          employeeEmail: 'ziad@hader.test',
          baseSalary: 14400,
          currency: 'EGP',
          effectiveFrom: '2026-12-01',
        ),
      ],
      page: 1,
      pageSize: 50,
      totalCount: 1,
      totalPages: 1,
    );
  }

  @override
  Future<PayrollRun?> getRun(int year, int month) async => currentRun;

  @override
  Future<PayrollItem> adjustItem({
    required String itemId,
    required double manualBonus,
    required double manualDeduction,
    String? reason,
  }) async {
    adjustCalled = true;
    final orig = currentRun!.items.first;
    return PayrollItem(
      id: orig.id,
      userId: orig.userId,
      employeeName: orig.employeeName,
      employeeEmail: orig.employeeEmail,
      year: orig.year,
      month: orig.month,
      runStatus: orig.runStatus,
      currency: orig.currency,
      baseSalary: orig.baseSalary,
      expectedWorkingDays: orig.expectedWorkingDays,
      presentDays: orig.presentDays,
      approvedPaidLeaveDays: orig.approvedPaidLeaveDays,
      unpaidLeaveDays: orig.unpaidLeaveDays,
      absentDays: orig.absentDays,
      effectiveLateMinutes: orig.effectiveLateMinutes,
      overtimeMinutes: orig.overtimeMinutes,
      lateDeduction: orig.lateDeduction,
      absenceDeduction: orig.absenceDeduction,
      unpaidLeaveDeduction: orig.unpaidLeaveDeduction,
      overtimeAmount: orig.overtimeAmount,
      manualBonus: manualBonus,
      manualDeduction: manualDeduction,
      manualAdjustmentReason: reason,
      netSalary: orig.baseSalary -
          orig.lateDeduction -
          orig.absenceDeduction -
          orig.unpaidLeaveDeduction -
          manualDeduction +
          orig.overtimeAmount +
          manualBonus,
    );
  }

  @override
  Future<PayrollRun> lockRun(int year, int month) async {
    lockCalled = true;
    return PayrollRun(
      id: currentRun!.id,
      year: year,
      month: month,
      status: PayrollRunStatus.locked,
      rulesSnapshot: currentRun!.rulesSnapshot,
      generatedAtUtc: currentRun!.generatedAtUtc,
      lockedAtUtc: DateTime.utc(2026, 12, 14),
      items: currentRun!.items,
    );
  }
}

Widget _wrapPayrollApp(Widget child, _FakePayrollRepository repo) {
  return ProviderScope(
    overrides: [
      payrollRepositoryProvider.overrideWithValue(repo),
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
  testWidgets('EmployeePayslipsScreen renders empty state', (tester) async {
    await tester.pumpWidget(
      _wrapPayrollApp(
        const EmployeePayslipsScreen(),
        _FakePayrollRepository(),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('No finalized payslips available yet'), findsOneWidget);
  });

  testWidgets('EmployeePayslipsScreen renders error state and retry', (tester) async {
    await tester.pumpWidget(
      _wrapPayrollApp(
        const EmployeePayslipsScreen(),
        _FakePayrollRepository(shouldFail: true),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Re-check'), findsOneWidget);
  });

  testWidgets('EmployeePayslipsScreen renders locked payslip breakdown', (tester) async {
    final repo = _FakePayrollRepository(
      myPayslips: const [
        PayrollItem(
          id: 'p1',
          userId: 'u1',
          employeeName: 'Ziad Khaled',
          employeeEmail: 'ziad@hader.test',
          year: 2026,
          month: 12,
          runStatus: PayrollRunStatus.locked,
          currency: 'EGP',
          baseSalary: 14400,
          expectedWorkingDays: 22,
          presentDays: 21,
          approvedPaidLeaveDays: 1,
          unpaidLeaveDays: 0,
          absentDays: 0,
          effectiveLateMinutes: 15,
          overtimeMinutes: 60,
          lateDeduction: 15,
          absenceDeduction: 0,
          unpaidLeaveDeduction: 0,
          overtimeAmount: 90,
          manualBonus: 200,
          manualDeduction: 0,
          manualAdjustmentReason: 'Performance award',
          netSalary: 14675,
        ),
      ],
    );

    await tester.pumpWidget(_wrapPayrollApp(const EmployeePayslipsScreen(), repo));
    await tester.pumpAndSettle();

    expect(find.text('2026-12'), findsOneWidget);
    await tester.tap(find.text('2026-12'));
    await tester.pumpAndSettle();

    expect(find.text('14400.00 EGP'), findsOneWidget);
    expect(find.text('14675.00 EGP'), findsOneWidget);
  });

  testWidgets('AdminPayrollScreen adjusts item, locks run, and updates rules', (tester) async {
    final rule = PayrollRule(
      dailyDivisor: 30,
      standardDailyHours: 8,
      lateDeductionMode: LateDeductionMode.perMinuteProportional,
      lateDeductionValue: 1,
      absenceDeductionFactor: 1,
      unpaidLeaveDeductionFactor: 1,
      overtimeThresholdMinutes: 30,
      overtimeRateMultiplier: 1.5,
      updatedAtUtc: DateTime.utc(2026, 12, 1),
    );
    final repo = _FakePayrollRepository(
      currentRun: PayrollRun(
        id: 'run1',
        year: 2026,
        month: 12,
        status: PayrollRunStatus.draft,
        rulesSnapshot: rule,
        generatedAtUtc: DateTime.utc(2026, 12, 14),
        items: const [
          PayrollItem(
            id: 'i1',
            userId: 'u1',
            employeeName: 'Ziad Khaled',
            employeeEmail: 'ziad@hader.test',
            year: 2026,
            month: 12,
            runStatus: PayrollRunStatus.draft,
            currency: 'EGP',
            baseSalary: 14400,
            expectedWorkingDays: 22,
            presentDays: 22,
            approvedPaidLeaveDays: 0,
            unpaidLeaveDays: 0,
            absentDays: 0,
            effectiveLateMinutes: 0,
            overtimeMinutes: 0,
            lateDeduction: 0,
            absenceDeduction: 0,
            unpaidLeaveDeduction: 0,
            overtimeAmount: 0,
            manualBonus: 0,
            manualDeduction: 0,
            netSalary: 14400,
          ),
        ],
      ),
    );

    await tester.pumpWidget(_wrapPayrollApp(const AdminPayrollScreen(), repo));
    await tester.pumpAndSettle();

    // Open adjustment dialog & submit with reason
    await tester.tap(find.text('Adjust Bonus / Deduction'));
    await tester.pumpAndSettle();
    await tester.enterText(
      find.widgetWithText(TextFormField, 'Manual Bonus'),
      '300',
    );
    await tester.enterText(
      find.widgetWithText(TextFormField, 'Adjustment Reason (required if > 0)'),
      'On-call coverage',
    );
    await tester.tap(find.widgetWithText(FilledButton, 'Save'));
    await tester.pumpAndSettle();
    expect(repo.adjustCalled, isTrue);

    // Lock month
    await tester.tap(find.text('Lock Month Permanently'));
    await tester.pumpAndSettle();
    await tester.tap(find.descendant(
      of: find.byType(AlertDialog),
      matching: find.byType(FilledButton),
    ));
    await tester.pumpAndSettle();
    expect(repo.lockCalled, isTrue);

    // Switch to Rules tab and save
    await tester.tap(find.text('Rules'));
    await tester.pumpAndSettle();
    await tester.ensureVisible(find.text('Save Payroll Rules'));
    await tester.tap(find.text('Save Payroll Rules'));
    await tester.pumpAndSettle();
    expect(repo.updateRulesCalled, isTrue);
  });
}
