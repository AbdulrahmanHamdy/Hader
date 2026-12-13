import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/location/location_service.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/core/security/biometric_crypto_service.dart';
import 'package:hader_mobile/core/settings/app_preferences_provider.dart';
import 'package:hader_mobile/features/auth/presentation/auth_controller.dart';
import 'package:hader_mobile/features/employee/data/attendance_models.dart';
import 'package:hader_mobile/features/employee/data/attendance_repository.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

final locationServiceProvider = Provider<LocationService>(
  (ref) => LocationService(),
);

final attendanceRepositoryProvider = Provider<AttendanceRepository>(
  (ref) => AttendanceRepository(ref.watch(dioClientProvider).dio),
);

class EmployeeState {
  final bool isLoading;
  final bool isActionBusy;
  final bool isHistoryLoading;
  final AttendanceStatus? status;
  final LocationSnapshot? location;
  final LocationReadError? locationError;
  final double? previewDistanceMeters;
  final MonthlySummary? summary;
  final int selectedYear;
  final int selectedMonth;
  final List<AttendanceRecord> history;
  final int historyPage;
  final int historyTotalPages;
  final String? filterFrom;
  final String? filterTo;
  final String? errorMessage;
  final String? feedbackMessage;

  const EmployeeState({
    this.isLoading = false,
    this.isActionBusy = false,
    this.isHistoryLoading = false,
    this.status,
    this.location,
    this.locationError,
    this.previewDistanceMeters,
    this.summary,
    required this.selectedYear,
    required this.selectedMonth,
    this.history = const [],
    this.historyPage = 1,
    this.historyTotalPages = 1,
    this.filterFrom,
    this.filterTo,
    this.errorMessage,
    this.feedbackMessage,
  });

  bool get isInsideGeofence {
    final s = status;
    final loc = location;
    final dist = previewDistanceMeters;
    if (s == null || loc == null || dist == null) return false;
    if (loc.isMocked) return false;
    if (loc.accuracyMeters <= 0 ||
        loc.accuracyMeters > s.office.maxAccuracyMeters) {
      return false;
    }
    return dist <= s.office.allowedRadiusMeters;
  }

  bool get canCheckIn =>
      !isActionBusy &&
      status != null &&
      status!.today?.checkInUtc == null &&
      isInsideGeofence;

  bool get canCheckOut =>
      !isActionBusy &&
      status != null &&
      status!.today?.checkInUtc != null &&
      status!.today?.checkOutUtc == null &&
      isInsideGeofence;

  EmployeeState copyWith({
    bool? isLoading,
    bool? isActionBusy,
    bool? isHistoryLoading,
    AttendanceStatus? status,
    LocationSnapshot? location,
    LocationReadError? locationError,
    bool clearLocationError = false,
    double? previewDistanceMeters,
    MonthlySummary? summary,
    int? selectedYear,
    int? selectedMonth,
    List<AttendanceRecord>? history,
    int? historyPage,
    int? historyTotalPages,
    String? filterFrom,
    String? filterTo,
    bool clearFilters = false,
    String? errorMessage,
    bool clearError = false,
    String? feedbackMessage,
    bool clearFeedback = false,
  }) {
    return EmployeeState(
      isLoading: isLoading ?? this.isLoading,
      isActionBusy: isActionBusy ?? this.isActionBusy,
      isHistoryLoading: isHistoryLoading ?? this.isHistoryLoading,
      status: status ?? this.status,
      location: location ?? this.location,
      locationError:
          clearLocationError ? null : (locationError ?? this.locationError),
      previewDistanceMeters:
          previewDistanceMeters ?? this.previewDistanceMeters,
      summary: summary ?? this.summary,
      selectedYear: selectedYear ?? this.selectedYear,
      selectedMonth: selectedMonth ?? this.selectedMonth,
      history: history ?? this.history,
      historyPage: historyPage ?? this.historyPage,
      historyTotalPages: historyTotalPages ?? this.historyTotalPages,
      filterFrom: clearFilters ? null : (filterFrom ?? this.filterFrom),
      filterTo: clearFilters ? null : (filterTo ?? this.filterTo),
      errorMessage: clearError ? null : (errorMessage ?? this.errorMessage),
      feedbackMessage:
          clearFeedback ? null : (feedbackMessage ?? this.feedbackMessage),
    );
  }
}

final employeeControllerProvider =
    StateNotifierProvider.autoDispose<EmployeeController, EmployeeState>((ref) {
  final now = DateTime.now();
  return EmployeeController(
    repo: ref.watch(attendanceRepositoryProvider),
    locationService: ref.watch(locationServiceProvider),
    crypto: ref.watch(biometricCryptoProvider),
    ref: ref,
    initialYear: now.year,
    initialMonth: now.month,
  );
});

class EmployeeController extends StateNotifier<EmployeeState> {
  final AttendanceRepository _repo;
  final LocationService _locationService;
  final BiometricCryptoService _crypto;
  final Ref _ref;

  EmployeeController({
    required AttendanceRepository repo,
    required LocationService locationService,
    required BiometricCryptoService crypto,
    required Ref ref,
    required int initialYear,
    required int initialMonth,
  })  : _repo = repo,
        _locationService = locationService,
        _crypto = crypto,
        _ref = ref,
        super(EmployeeState(
          selectedYear: initialYear,
          selectedMonth: initialMonth,
        ));

  Future<void> refreshAll(AppLocalizations l10n) async {
    state = state.copyWith(isLoading: true, clearError: true, clearFeedback: true);

    try {
      final status = await _repo.getStatus();
      final summary = await _repo.getMySummary(
        year: state.selectedYear,
        month: state.selectedMonth,
      );
      final historyPage = await _repo.getMyHistory(
        fromDate: state.filterFrom,
        toDate: state.filterTo,
        page: 1,
      );

      state = state.copyWith(
        status: status,
        summary: summary,
        history: historyPage.items,
        historyPage: historyPage.page,
        historyTotalPages: historyPage.totalPages,
        isLoading: false,
      );

      await refreshLocationOnly();
    } on ApiException catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<void> refreshLocationOnly() async {
    final result = await _locationService.readCurrentLocation();
    if (!result.isSuccess) {
      state = state.copyWith(locationError: result.error);
      return;
    }

    final snap = result.snapshot!;
    final office = state.status?.office;
    final dist = office != null
        ? LocationService.previewHaversineMeters(
            snap.latitude,
            snap.longitude,
            office.latitude,
            office.longitude,
          )
        : null;

    state = state.copyWith(
      location: snap,
      clearLocationError: true,
      previewDistanceMeters: dist,
    );
  }

  Future<void> performCheckIn(AppLocalizations l10n) =>
      _performAttendanceAction(isCheckIn: true, l10n: l10n);

  Future<void> performCheckOut(AppLocalizations l10n) =>
      _performAttendanceAction(isCheckIn: false, l10n: l10n);

  Future<void> _performAttendanceAction({
    required bool isCheckIn,
    required AppLocalizations l10n,
  }) async {
    if (state.isActionBusy) return;
    final userEmail = _ref.read(authControllerProvider).user?.email;
    if (userEmail == null) return;

    state = state.copyWith(
      isActionBusy: true,
      clearError: true,
      clearFeedback: true,
    );

    try {
      // 1) Read fresh foreground location at the moment of action
      await refreshLocationOnly();
      final loc = state.location;
      if (loc == null || !state.isInsideGeofence) {
        state = state.copyWith(isActionBusy: false);
        return;
      }

      // 2) Request single-use challenge (expires in 2 minutes)
      final challenge = await _repo.requestAttendanceChallenge(
        isCheckIn ? 'CheckIn' : 'CheckOut',
      );

      // 3) Prompt biometric hardware signature
      final alias = BiometricCryptoService.keyAliasForEmail(userEmail);
      final signature = await _crypto.signChallenge(
        alias: alias,
        nonce: challenge.nonce,
        promptTitle: l10n.biometricPromptTitle,
        promptSubtitle:
            isCheckIn ? l10n.biometricPromptCheckIn : l10n.biometricPromptCheckOut,
        cancelLabel: l10n.cancelLabel,
      );

      // 4) Submit to server for authoritative verification
      if (isCheckIn) {
        await _repo.checkIn(
          challengeId: challenge.challengeId,
          signature: signature,
          latitude: loc.latitude,
          longitude: loc.longitude,
          accuracyMeters: loc.accuracyMeters,
          isMockLocation: loc.isMocked,
        );
      } else {
        await _repo.checkOut(
          challengeId: challenge.challengeId,
          signature: signature,
          latitude: loc.latitude,
          longitude: loc.longitude,
          accuracyMeters: loc.accuracyMeters,
          isMockLocation: loc.isMocked,
        );
      }

      await refreshAll(l10n);
      state = state.copyWith(
        isActionBusy: false,
        feedbackMessage:
            isCheckIn ? l10n.checkInSuccessMsg : l10n.checkOutSuccessMsg,
      );
    } on ApiException catch (e) {
      state = state.copyWith(
        isActionBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
    } on BiometricCryptoException catch (e) {
      final msg = switch (e.code) {
        BiometricSignErrorCode.keyInvalidated ||
        BiometricSignErrorCode.keyNotFound =>
          l10n.biometricKeyInvalidated,
        BiometricSignErrorCode.cancelled => l10n.biometricCancelled,
        BiometricSignErrorCode.lockout => l10n.biometricLockout,
        BiometricSignErrorCode.failed => e.message,
      };
      state = state.copyWith(isActionBusy: false, errorMessage: msg);
    }
  }

  Future<void> changeSummaryMonth(int year, int month, AppLocalizations l10n) async {
    state = state.copyWith(selectedYear: year, selectedMonth: month, clearError: true);
    try {
      final summary = await _repo.getMySummary(year: year, month: month);
      state = state.copyWith(summary: summary);
    } on ApiException catch (e) {
      state = state.copyWith(errorMessage: e.localizedMessage(l10n));
    }
  }

  Future<void> applyDateFilter(String? from, String? to, AppLocalizations l10n) async {
    state = state.copyWith(
      filterFrom: from,
      filterTo: to,
      clearFilters: from == null && to == null,
      isHistoryLoading: true,
      clearError: true,
    );
    try {
      final res = await _repo.getMyHistory(fromDate: from, toDate: to, page: 1);
      state = state.copyWith(
        history: res.items,
        historyPage: res.page,
        historyTotalPages: res.totalPages,
        isHistoryLoading: false,
      );
    } on ApiException catch (e) {
      state = state.copyWith(
        isHistoryLoading: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<void> loadMoreHistory(AppLocalizations l10n) async {
    if (state.isHistoryLoading || state.historyPage >= state.historyTotalPages) {
      return;
    }

    state = state.copyWith(isHistoryLoading: true);
    try {
      final next = await _repo.getMyHistory(
        fromDate: state.filterFrom,
        toDate: state.filterTo,
        page: state.historyPage + 1,
      );
      state = state.copyWith(
        history: [...state.history, ...next.items],
        historyPage: next.page,
        historyTotalPages: next.totalPages,
        isHistoryLoading: false,
      );
    } on ApiException catch (e) {
      state = state.copyWith(
        isHistoryLoading: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<bool> changeOwnPassword({
    required String currentPassword,
    required String newPassword,
    required AppLocalizations l10n,
  }) async {
    state = state.copyWith(isActionBusy: true, clearError: true, clearFeedback: true);
    try {
      await _ref.read(authRepositoryProvider).changePassword(
            currentPassword: currentPassword,
            newPassword: newPassword,
          );
      state = state.copyWith(
        isActionBusy: false,
        feedbackMessage: l10n.passwordChangedSuccess,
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
}
