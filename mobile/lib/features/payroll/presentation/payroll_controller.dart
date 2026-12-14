import 'dart:typed_data';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/auth/presentation/auth_controller.dart';
import 'package:hader_mobile/features/payroll/data/payroll_models.dart';
import 'package:hader_mobile/features/payroll/data/payroll_repository.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class EmployeePayslipState {
  final bool isLoading;
  final List<PayrollItem> payslips;
  final String? errorMessage;

  const EmployeePayslipState({
    this.isLoading = false,
    this.payslips = const [],
    this.errorMessage,
  });

  EmployeePayslipState copyWith({
    bool? isLoading,
    List<PayrollItem>? payslips,
    String? errorMessage,
    bool clearError = false,
  }) {
    return EmployeePayslipState(
      isLoading: isLoading ?? this.isLoading,
      payslips: payslips ?? this.payslips,
      errorMessage: clearError ? null : (errorMessage ?? this.errorMessage),
    );
  }
}

class AdminPayrollState {
  final int year;
  final int month;
  final bool isLoading;
  final bool isActionBusy;
  final PayrollRun? currentRun;
  final List<SalaryProfileItem> salaries;
  final PayrollRule? rules;
  final String? errorMessage;
  final String? feedbackMessage;

  AdminPayrollState({
    int? year,
    int? month,
    this.isLoading = false,
    this.isActionBusy = false,
    this.currentRun,
    this.salaries = const [],
    this.rules,
    this.errorMessage,
    this.feedbackMessage,
  })  : year = year ?? DateTime.now().year,
        month = month ?? DateTime.now().month;

  AdminPayrollState copyWith({
    int? year,
    int? month,
    bool? isLoading,
    bool? isActionBusy,
    PayrollRun? currentRun,
    bool clearRun = false,
    List<SalaryProfileItem>? salaries,
    PayrollRule? rules,
    String? errorMessage,
    bool clearError = false,
    String? feedbackMessage,
    bool clearFeedback = false,
  }) {
    return AdminPayrollState(
      year: year ?? this.year,
      month: month ?? this.month,
      isLoading: isLoading ?? this.isLoading,
      isActionBusy: isActionBusy ?? this.isActionBusy,
      currentRun: clearRun ? null : (currentRun ?? this.currentRun),
      salaries: salaries ?? this.salaries,
      rules: rules ?? this.rules,
      errorMessage: clearError ? null : (errorMessage ?? this.errorMessage),
      feedbackMessage:
          clearFeedback ? null : (feedbackMessage ?? this.feedbackMessage),
    );
  }
}

final payrollRepositoryProvider = Provider<PayrollRepository>(
  (ref) => PayrollRepository(ref.watch(dioClientProvider).dio),
);

final employeePayslipControllerProvider =
    StateNotifierProvider<EmployeePayslipController, EmployeePayslipState>((ref) {
  return EmployeePayslipController(ref.watch(payrollRepositoryProvider));
});

final adminPayrollControllerProvider =
    StateNotifierProvider<AdminPayrollController, AdminPayrollState>((ref) {
  return AdminPayrollController(ref.watch(payrollRepositoryProvider));
});

class EmployeePayslipController extends StateNotifier<EmployeePayslipState> {
  final PayrollRepository _repo;

  EmployeePayslipController(this._repo) : super(const EmployeePayslipState());

  Future<void> loadPayslips(AppLocalizations l10n) async {
    state = state.copyWith(isLoading: true, clearError: true);
    try {
      final list = await _repo.getMyPayslips();
      state = state.copyWith(isLoading: false, payslips: list);
    } on ApiException catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }
}

class AdminPayrollController extends StateNotifier<AdminPayrollState> {
  final PayrollRepository _repo;

  AdminPayrollController(this._repo) : super(AdminPayrollState());

  Future<void> loadAll(AppLocalizations l10n) async {
    state = state.copyWith(
      isLoading: true,
      clearError: true,
      clearFeedback: true,
    );
    try {
      final results = await Future.wait([
        _repo.getRun(state.year, state.month),
        _repo.getSalaries(),
        _repo.getRules(),
      ]);

      state = state.copyWith(
        isLoading: false,
        currentRun: results[0] as PayrollRun?,
        clearRun: results[0] == null,
        salaries: (results[1] as dynamic).items as List<SalaryProfileItem>,
        rules: results[2] as PayrollRule,
      );
    } on ApiException catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<void> selectPeriod(int year, int month, AppLocalizations l10n) async {
    state = state.copyWith(
      year: year,
      month: month,
      isLoading: true,
      clearError: true,
      clearFeedback: true,
    );
    try {
      final run = await _repo.getRun(year, month);
      state = state.copyWith(
        isLoading: false,
        currentRun: run,
        clearRun: run == null,
      );
    } on ApiException catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<void> generateDraft(AppLocalizations l10n) async {
    state = state.copyWith(
      isActionBusy: true,
      clearError: true,
      clearFeedback: true,
    );
    try {
      final run = await _repo.generateDraft(state.year, state.month);
      state = state.copyWith(isActionBusy: false, currentRun: run);
    } on ApiException catch (e) {
      state = state.copyWith(
        isActionBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<bool> adjustItem({
    required AppLocalizations l10n,
    required String itemId,
    required double manualBonus,
    required double manualDeduction,
    String? reason,
  }) async {
    state = state.copyWith(isActionBusy: true, clearError: true);
    try {
      final updated = await _repo.adjustItem(
        itemId: itemId,
        manualBonus: manualBonus,
        manualDeduction: manualDeduction,
        reason: reason,
      );
      final run = state.currentRun;
      if (run != null) {
        final nextItems =
            run.items.map((i) => i.id == itemId ? updated : i).toList();
        state = state.copyWith(
          isActionBusy: false,
          currentRun: PayrollRun(
            id: run.id,
            year: run.year,
            month: run.month,
            status: run.status,
            rulesSnapshot: run.rulesSnapshot,
            generatedAtUtc: run.generatedAtUtc,
            lockedAtUtc: run.lockedAtUtc,
            items: nextItems,
          ),
        );
      } else {
        state = state.copyWith(isActionBusy: false);
      }
      return true;
    } on ApiException catch (e) {
      state = state.copyWith(
        isActionBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
      return false;
    }
  }

  Future<void> lockRun(AppLocalizations l10n) async {
    state = state.copyWith(
      isActionBusy: true,
      clearError: true,
      clearFeedback: true,
    );
    try {
      final locked = await _repo.lockRun(state.year, state.month);
      state = state.copyWith(isActionBusy: false, currentRun: locked);
    } on ApiException catch (e) {
      state = state.copyWith(
        isActionBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<bool> setSalary({
    required AppLocalizations l10n,
    required String userId,
    required double baseSalary,
    required String currency,
    required String effectiveFrom,
  }) async {
    state = state.copyWith(isActionBusy: true, clearError: true);
    try {
      final updated = await _repo.setSalary(
        userId: userId,
        baseSalary: baseSalary,
        currency: currency,
        effectiveFrom: effectiveFrom,
      );
      final nextSalaries = state.salaries
          .map((s) => s.userId == userId ? updated : s)
          .toList();
      state = state.copyWith(isActionBusy: false, salaries: nextSalaries);
      return true;
    } on ApiException catch (e) {
      state = state.copyWith(
        isActionBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
      return false;
    }
  }

  Future<bool> updateRules(PayrollRule rule, AppLocalizations l10n) async {
    state = state.copyWith(
      isActionBusy: true,
      clearError: true,
      clearFeedback: true,
    );
    try {
      final updated = await _repo.updateRules(rule);
      state = state.copyWith(
        isActionBusy: false,
        rules: updated,
        feedbackMessage: l10n.rulesSavedMessage,
      );
      return true;
    } on ApiException catch (e) {
      state = state.copyWith(
        isActionBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
      return false;
    }
  }

  Future<Uint8List> exportExcel() =>
      _repo.exportRunExcel(state.year, state.month);
}
