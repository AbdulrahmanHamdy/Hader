import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/auth/presentation/auth_controller.dart';
import 'package:hader_mobile/features/leave/data/leave_models.dart';
import 'package:hader_mobile/features/leave/data/leave_repository.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

final leaveRepositoryProvider = Provider<LeaveRepository>(
  (ref) => LeaveRepository(ref.watch(dioClientProvider).dio),
);

class EmployeeLeaveState {
  final bool isLoading;
  final bool isBusy;
  final LeaveBalance? balance;
  final List<LeaveRequestItem> requests;
  final int page;
  final int totalPages;
  final String? errorMessage;

  const EmployeeLeaveState({
    this.isLoading = false,
    this.isBusy = false,
    this.balance,
    this.requests = const [],
    this.page = 1,
    this.totalPages = 1,
    this.errorMessage,
  });

  EmployeeLeaveState copyWith({
    bool? isLoading,
    bool? isBusy,
    LeaveBalance? balance,
    List<LeaveRequestItem>? requests,
    int? page,
    int? totalPages,
    String? errorMessage,
    bool clearError = false,
  }) {
    return EmployeeLeaveState(
      isLoading: isLoading ?? this.isLoading,
      isBusy: isBusy ?? this.isBusy,
      balance: balance ?? this.balance,
      requests: requests ?? this.requests,
      page: page ?? this.page,
      totalPages: totalPages ?? this.totalPages,
      errorMessage: clearError ? null : (errorMessage ?? this.errorMessage),
    );
  }
}

final employeeLeaveControllerProvider = StateNotifierProvider.autoDispose<
    EmployeeLeaveController, EmployeeLeaveState>(
  (ref) => EmployeeLeaveController(ref.watch(leaveRepositoryProvider)),
);

class EmployeeLeaveController extends StateNotifier<EmployeeLeaveState> {
  final LeaveRepository _repo;

  EmployeeLeaveController(this._repo) : super(const EmployeeLeaveState());

  Future<void> loadAll(AppLocalizations l10n) async {
    state = state.copyWith(isLoading: true, clearError: true);
    try {
      final bal = await _repo.getMyBalance();
      final reqs = await _repo.getMyRequests(page: 1);
      state = state.copyWith(
        balance: bal,
        requests: reqs.items,
        page: reqs.page,
        totalPages: reqs.totalPages,
        isLoading: false,
      );
    } on ApiException catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<bool> submitRequest({
    required LeaveType type,
    required String startDate,
    required String endDate,
    int? permissionMinutes,
    required String reason,
    String? attachmentPath,
    String? attachmentFileName,
    required AppLocalizations l10n,
  }) async {
    state = state.copyWith(isBusy: true, clearError: true);
    try {
      await _repo.createRequest(
        type: type,
        startDate: startDate,
        endDate: endDate,
        permissionMinutes: permissionMinutes,
        reason: reason,
        attachmentPath: attachmentPath,
        attachmentFileName: attachmentFileName,
      );
      await loadAll(l10n);
      state = state.copyWith(isBusy: false);
      return true;
    } on ApiException catch (e) {
      state = state.copyWith(
        isBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
      return false;
    }
  }

  Future<void> cancelPending(String id, AppLocalizations l10n) async {
    state = state.copyWith(isBusy: true, clearError: true);
    try {
      await _repo.cancelMyRequest(id);
      await loadAll(l10n);
      state = state.copyWith(isBusy: false);
    } on ApiException catch (e) {
      state = state.copyWith(
        isBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }
}

class AdminLeaveState {
  final bool isLoading;
  final bool isBusy;
  final RequestStatus? statusFilter;
  final List<LeaveRequestItem> requests;
  final List<LeaveBalance> balances;
  final int year;
  final String? errorMessage;

  const AdminLeaveState({
    this.isLoading = false,
    this.isBusy = false,
    this.statusFilter = RequestStatus.pending,
    this.requests = const [],
    this.balances = const [],
    required this.year,
    this.errorMessage,
  });

  AdminLeaveState copyWith({
    bool? isLoading,
    bool? isBusy,
    RequestStatus? statusFilter,
    bool clearStatusFilter = false,
    List<LeaveRequestItem>? requests,
    List<LeaveBalance>? balances,
    int? year,
    String? errorMessage,
    bool clearError = false,
  }) {
    return AdminLeaveState(
      isLoading: isLoading ?? this.isLoading,
      isBusy: isBusy ?? this.isBusy,
      statusFilter:
          clearStatusFilter ? null : (statusFilter ?? this.statusFilter),
      requests: requests ?? this.requests,
      balances: balances ?? this.balances,
      year: year ?? this.year,
      errorMessage: clearError ? null : (errorMessage ?? this.errorMessage),
    );
  }
}

final adminLeaveControllerProvider =
    StateNotifierProvider.autoDispose<AdminLeaveController, AdminLeaveState>(
  (ref) => AdminLeaveController(
    ref.watch(leaveRepositoryProvider),
    DateTime.now().year,
  ),
);

class AdminLeaveController extends StateNotifier<AdminLeaveState> {
  final LeaveRepository _repo;

  AdminLeaveController(this._repo, int year)
      : super(AdminLeaveState(year: year));

  Future<void> loadAll(AppLocalizations l10n) async {
    state = state.copyWith(isLoading: true, clearError: true);
    try {
      final reqs = await _repo.getAdminRequests(
        status: state.statusFilter,
        pageSize: 50,
      );
      final bals = await _repo.getAdminBalances(year: state.year);
      state = state.copyWith(
        requests: reqs.items,
        balances: bals.items,
        isLoading: false,
      );
    } on ApiException catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<void> setStatusFilter(
    RequestStatus? status,
    AppLocalizations l10n,
  ) async {
    state = state.copyWith(
      statusFilter: status,
      clearStatusFilter: status == null,
    );
    await loadAll(l10n);
  }

  Future<void> approve(String id, AppLocalizations l10n) async {
    state = state.copyWith(isBusy: true, clearError: true);
    try {
      await _repo.approveRequest(id);
      await loadAll(l10n);
      state = state.copyWith(isBusy: false);
    } on ApiException catch (e) {
      state = state.copyWith(
        isBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<bool> reject(String id, String reason, AppLocalizations l10n) async {
    state = state.copyWith(isBusy: true, clearError: true);
    try {
      await _repo.rejectRequest(id, reason);
      await loadAll(l10n);
      state = state.copyWith(isBusy: false);
      return true;
    } on ApiException catch (e) {
      state = state.copyWith(
        isBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
      return false;
    }
  }

  Future<void> cancelApproved(String id, AppLocalizations l10n) async {
    state = state.copyWith(isBusy: true, clearError: true);
    try {
      await _repo.cancelApprovedRequest(id);
      await loadAll(l10n);
      state = state.copyWith(isBusy: false);
    } on ApiException catch (e) {
      state = state.copyWith(
        isBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<bool> updateBalance({
    required String userId,
    required double annualTotal,
    required double sickTotal,
    required AppLocalizations l10n,
  }) async {
    state = state.copyWith(isBusy: true, clearError: true);
    try {
      await _repo.setBalance(
        userId: userId,
        year: state.year,
        annualTotalDays: annualTotal,
        sickTotalDays: sickTotal,
      );
      await loadAll(l10n);
      state = state.copyWith(isBusy: false);
      return true;
    } on ApiException catch (e) {
      state = state.copyWith(
        isBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
      return false;
    }
  }
}
