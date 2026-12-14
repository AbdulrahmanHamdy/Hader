import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/auth/presentation/auth_controller.dart';
import 'package:hader_mobile/features/corrections/data/correction_models.dart';
import 'package:hader_mobile/features/corrections/data/correction_repository.dart';
import 'package:hader_mobile/features/leave/data/leave_models.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

final correctionRepositoryProvider = Provider<CorrectionRepository>(
  (ref) => CorrectionRepository(ref.watch(dioClientProvider).dio),
);

class EmployeeCorrectionState {
  final bool isLoading;
  final bool isBusy;
  final List<CorrectionRequestItem> items;
  final String? errorMessage;

  const EmployeeCorrectionState({
    this.isLoading = false,
    this.isBusy = false,
    this.items = const [],
    this.errorMessage,
  });

  EmployeeCorrectionState copyWith({
    bool? isLoading,
    bool? isBusy,
    List<CorrectionRequestItem>? items,
    String? errorMessage,
    bool clearError = false,
  }) {
    return EmployeeCorrectionState(
      isLoading: isLoading ?? this.isLoading,
      isBusy: isBusy ?? this.isBusy,
      items: items ?? this.items,
      errorMessage: clearError ? null : (errorMessage ?? this.errorMessage),
    );
  }
}

final employeeCorrectionControllerProvider = StateNotifierProvider.autoDispose<
    EmployeeCorrectionController, EmployeeCorrectionState>(
  (ref) => EmployeeCorrectionController(ref.watch(correctionRepositoryProvider)),
);

class EmployeeCorrectionController
    extends StateNotifier<EmployeeCorrectionState> {
  final CorrectionRepository _repo;

  EmployeeCorrectionController(this._repo)
      : super(const EmployeeCorrectionState());

  Future<void> loadAll(AppLocalizations l10n) async {
    state = state.copyWith(isLoading: true, clearError: true);
    try {
      final res = await _repo.getMyRequests(pageSize: 50);
      state = state.copyWith(items: res.items, isLoading: false);
    } on ApiException catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<bool> submit({
    required String workDate,
    DateTime? proposedCheckInUtc,
    DateTime? proposedCheckOutUtc,
    required String reason,
    required AppLocalizations l10n,
  }) async {
    state = state.copyWith(isBusy: true, clearError: true);
    try {
      await _repo.createRequest(
        workDate: workDate,
        proposedCheckInUtc: proposedCheckInUtc,
        proposedCheckOutUtc: proposedCheckOutUtc,
        reason: reason,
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

  Future<void> cancel(String id, AppLocalizations l10n) async {
    state = state.copyWith(isBusy: true, clearError: true);
    try {
      await _repo.cancelRequest(id);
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

class AdminCorrectionState {
  final bool isLoading;
  final bool isBusy;
  final RequestStatus? statusFilter;
  final List<CorrectionRequestItem> items;
  final String? errorMessage;

  const AdminCorrectionState({
    this.isLoading = false,
    this.isBusy = false,
    this.statusFilter = RequestStatus.pending,
    this.items = const [],
    this.errorMessage,
  });

  AdminCorrectionState copyWith({
    bool? isLoading,
    bool? isBusy,
    RequestStatus? statusFilter,
    bool clearStatusFilter = false,
    List<CorrectionRequestItem>? items,
    String? errorMessage,
    bool clearError = false,
  }) {
    return AdminCorrectionState(
      isLoading: isLoading ?? this.isLoading,
      isBusy: isBusy ?? this.isBusy,
      statusFilter:
          clearStatusFilter ? null : (statusFilter ?? this.statusFilter),
      items: items ?? this.items,
      errorMessage: clearError ? null : (errorMessage ?? this.errorMessage),
    );
  }
}

final adminCorrectionControllerProvider = StateNotifierProvider.autoDispose<
    AdminCorrectionController, AdminCorrectionState>(
  (ref) => AdminCorrectionController(ref.watch(correctionRepositoryProvider)),
);

class AdminCorrectionController extends StateNotifier<AdminCorrectionState> {
  final CorrectionRepository _repo;

  AdminCorrectionController(this._repo) : super(const AdminCorrectionState());

  Future<void> loadAll(AppLocalizations l10n) async {
    state = state.copyWith(isLoading: true, clearError: true);
    try {
      final res = await _repo.getAdminRequests(
        status: state.statusFilter,
        pageSize: 50,
      );
      state = state.copyWith(items: res.items, isLoading: false);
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
}
