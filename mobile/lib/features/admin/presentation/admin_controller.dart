import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/admin/data/admin_models.dart';
import 'package:hader_mobile/features/admin/data/admin_repository.dart';
import 'package:hader_mobile/features/auth/presentation/auth_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

final adminRepositoryProvider = Provider<AdminRepository>(
  (ref) => AdminRepository(ref.watch(dioClientProvider).dio),
);

class AdminState {
  final bool isLoading;
  final bool isActionBusy;
  final DashboardStats? dashboard;
  final List<EmployeeListItem> employees;
  final String employeeSearch;
  final bool? employeeActiveFilter;
  final CompanySettingsModel? settings;
  final List<HolidayItem> holidays;
  final List<AttendanceAdminItem> attendance;
  final int attendancePage;
  final int attendanceTotalPages;
  final String? attendanceEmployeeId;
  final String? attendanceFrom;
  final String? attendanceTo;
  final bool missingCheckOutOnly;
  final String? errorMessage;
  final String? feedbackMessage;

  const AdminState({
    this.isLoading = false,
    this.isActionBusy = false,
    this.dashboard,
    this.employees = const [],
    this.employeeSearch = '',
    this.employeeActiveFilter,
    this.settings,
    this.holidays = const [],
    this.attendance = const [],
    this.attendancePage = 1,
    this.attendanceTotalPages = 1,
    this.attendanceEmployeeId,
    this.attendanceFrom,
    this.attendanceTo,
    this.missingCheckOutOnly = false,
    this.errorMessage,
    this.feedbackMessage,
  });

  AdminState copyWith({
    bool? isLoading,
    bool? isActionBusy,
    DashboardStats? dashboard,
    List<EmployeeListItem>? employees,
    String? employeeSearch,
    bool? employeeActiveFilter,
    bool clearEmployeeActiveFilter = false,
    CompanySettingsModel? settings,
    List<HolidayItem>? holidays,
    List<AttendanceAdminItem>? attendance,
    int? attendancePage,
    int? attendanceTotalPages,
    String? attendanceEmployeeId,
    bool clearAttendanceEmployee = false,
    String? attendanceFrom,
    String? attendanceTo,
    bool clearAttendanceDates = false,
    bool? missingCheckOutOnly,
    String? errorMessage,
    bool clearError = false,
    String? feedbackMessage,
    bool clearFeedback = false,
  }) {
    return AdminState(
      isLoading: isLoading ?? this.isLoading,
      isActionBusy: isActionBusy ?? this.isActionBusy,
      dashboard: dashboard ?? this.dashboard,
      employees: employees ?? this.employees,
      employeeSearch: employeeSearch ?? this.employeeSearch,
      employeeActiveFilter: clearEmployeeActiveFilter
          ? null
          : (employeeActiveFilter ?? this.employeeActiveFilter),
      settings: settings ?? this.settings,
      holidays: holidays ?? this.holidays,
      attendance: attendance ?? this.attendance,
      attendancePage: attendancePage ?? this.attendancePage,
      attendanceTotalPages: attendanceTotalPages ?? this.attendanceTotalPages,
      attendanceEmployeeId: clearAttendanceEmployee
          ? null
          : (attendanceEmployeeId ?? this.attendanceEmployeeId),
      attendanceFrom: clearAttendanceDates
          ? null
          : (attendanceFrom ?? this.attendanceFrom),
      attendanceTo:
          clearAttendanceDates ? null : (attendanceTo ?? this.attendanceTo),
      missingCheckOutOnly: missingCheckOutOnly ?? this.missingCheckOutOnly,
      errorMessage: clearError ? null : (errorMessage ?? this.errorMessage),
      feedbackMessage:
          clearFeedback ? null : (feedbackMessage ?? this.feedbackMessage),
    );
  }
}

final adminControllerProvider =
    StateNotifierProvider.autoDispose<AdminController, AdminState>((ref) {
  return AdminController(ref.watch(adminRepositoryProvider));
});

class AdminController extends StateNotifier<AdminState> {
  final AdminRepository _repo;

  AdminController(this._repo) : super(const AdminState());

  Future<void> loadAll(AppLocalizations l10n) async {
    state = state.copyWith(isLoading: true, clearError: true);
    try {
      final results = await Future.wait([
        _repo.getDashboard(),
        _repo.getEmployees(pageSize: 50),
        _repo.getSettings(),
        _repo.getHolidays(),
        _repo.getAttendance(page: 1),
      ]);

      final empPage = results[1] as dynamic;
      final attPage = results[4] as dynamic;

      state = state.copyWith(
        dashboard: results[0] as DashboardStats,
        employees: empPage.items as List<EmployeeListItem>,
        settings: results[2] as CompanySettingsModel,
        holidays: results[3] as List<HolidayItem>,
        attendance: attPage.items as List<AttendanceAdminItem>,
        attendancePage: attPage.page as int,
        attendanceTotalPages: attPage.totalPages as int,
        isLoading: false,
      );
    } on ApiException catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<void> refreshDashboard(AppLocalizations l10n) async {
    try {
      final dash = await _repo.getDashboard();
      state = state.copyWith(dashboard: dash, clearError: true);
    } on ApiException catch (e) {
      state = state.copyWith(errorMessage: e.localizedMessage(l10n));
    }
  }

  Future<void> searchEmployees({
    String? search,
    bool? isActive,
    bool clearActiveFilter = false,
    required AppLocalizations l10n,
  }) async {
    final nextSearch = search ?? state.employeeSearch;
    final nextActive =
        clearActiveFilter ? null : (isActive ?? state.employeeActiveFilter);

    state = state.copyWith(
      employeeSearch: nextSearch,
      employeeActiveFilter: nextActive,
      clearEmployeeActiveFilter: clearActiveFilter,
      clearError: true,
    );

    try {
      final res = await _repo.getEmployees(
        search: nextSearch,
        isActive: nextActive,
        pageSize: 50,
      );
      state = state.copyWith(employees: res.items);
    } on ApiException catch (e) {
      state = state.copyWith(errorMessage: e.localizedMessage(l10n));
    }
  }

  Future<void> refreshAttendance({
    String? employeeId,
    bool clearEmployee = false,
    String? from,
    String? to,
    bool clearDates = false,
    bool? missingCheckOutOnly,
    int page = 1,
    required AppLocalizations l10n,
  }) async {
    final nextEmp = clearEmployee ? null : (employeeId ?? state.attendanceEmployeeId);
    final nextFrom = clearDates ? null : (from ?? state.attendanceFrom);
    final nextTo = clearDates ? null : (to ?? state.attendanceTo);
    final nextMissing = missingCheckOutOnly ?? state.missingCheckOutOnly;

    state = state.copyWith(
      attendanceEmployeeId: nextEmp,
      clearAttendanceEmployee: clearEmployee,
      attendanceFrom: nextFrom,
      attendanceTo: nextTo,
      clearAttendanceDates: clearDates,
      missingCheckOutOnly: nextMissing,
      clearError: true,
    );

    try {
      final res = await _repo.getAttendance(
        employeeId: nextEmp,
        from: nextFrom,
        to: nextTo,
        missingCheckOutOnly: nextMissing,
        page: page,
      );
      state = state.copyWith(
        attendance: page == 1 ? res.items : [...state.attendance, ...res.items],
        attendancePage: res.page,
        attendanceTotalPages: res.totalPages,
      );
    } on ApiException catch (e) {
      state = state.copyWith(errorMessage: e.localizedMessage(l10n));
    }
  }

  Future<bool> saveSettings({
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
    required AppLocalizations l10n,
  }) async {
    state = state.copyWith(isActionBusy: true, clearError: true, clearFeedback: true);
    try {
      final updated = await _repo.updateSettings(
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
        correctionMaxDaysBack: correctionMaxDaysBack,
      );
      state = state.copyWith(
        settings: updated,
        isActionBusy: false,
        feedbackMessage: l10n.actionSuccessMsg,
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

  Future<bool> addHoliday(String date, String name, AppLocalizations l10n) async {
    state = state.copyWith(isActionBusy: true, clearError: true);
    try {
      await _repo.createHoliday(date, name);
      final list = await _repo.getHolidays();
      state = state.copyWith(
        holidays: list,
        isActionBusy: false,
        feedbackMessage: l10n.actionSuccessMsg,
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

  Future<void> removeHoliday(String id, AppLocalizations l10n) async {
    state = state.copyWith(isActionBusy: true, clearError: true);
    try {
      await _repo.deleteHoliday(id);
      final list = await _repo.getHolidays();
      state = state.copyWith(holidays: list, isActionBusy: false);
    } on ApiException catch (e) {
      state = state.copyWith(
        isActionBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }
}
