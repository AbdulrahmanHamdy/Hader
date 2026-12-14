import 'dart:typed_data';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/features/announcements/data/announcement_models.dart';
import 'package:hader_mobile/features/announcements/data/announcement_repository.dart';
import 'package:hader_mobile/features/auth/presentation/auth_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class AnnouncementState {
  final bool isLoading;
  final bool isActionBusy;
  final List<AnnouncementItem> items;
  final int unreadCount;
  final String? errorMessage;

  const AnnouncementState({
    this.isLoading = false,
    this.isActionBusy = false,
    this.items = const [],
    this.unreadCount = 0,
    this.errorMessage,
  });

  AnnouncementState copyWith({
    bool? isLoading,
    bool? isActionBusy,
    List<AnnouncementItem>? items,
    int? unreadCount,
    String? errorMessage,
    bool clearError = false,
  }) {
    return AnnouncementState(
      isLoading: isLoading ?? this.isLoading,
      isActionBusy: isActionBusy ?? this.isActionBusy,
      items: items ?? this.items,
      unreadCount: unreadCount ?? this.unreadCount,
      errorMessage: clearError ? null : (errorMessage ?? this.errorMessage),
    );
  }
}

final announcementRepositoryProvider = Provider<AnnouncementRepository>(
  (ref) => AnnouncementRepository(ref.watch(dioClientProvider).dio),
);

final announcementControllerProvider =
    StateNotifierProvider<AnnouncementController, AnnouncementState>((ref) {
  return AnnouncementController(ref.watch(announcementRepositoryProvider));
});

class AnnouncementController extends StateNotifier<AnnouncementState> {
  final AnnouncementRepository _repo;

  AnnouncementController(this._repo) : super(const AnnouncementState());

  Future<void> loadEmployeeAnnouncements(AppLocalizations l10n) async {
    state = state.copyWith(isLoading: true, clearError: true);
    try {
      final page = await _repo.getAnnouncements(pageSize: 50);
      state = state.copyWith(
        isLoading: false,
        items: page.items,
        unreadCount: page.unreadCount,
      );
    } on ApiException catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<void> refreshUnreadCount() async {
    try {
      final page = await _repo.getAnnouncements(pageSize: 1);
      if (mounted) {
        state = state.copyWith(unreadCount: page.unreadCount);
      }
    } catch (_) {}
  }

  Future<void> markRead(String id, AppLocalizations l10n) async {
    try {
      final updated = await _repo.markRead(id);
      final wasUnread = state.items.any((a) => a.id == id && !a.isRead);
      final nextItems =
          state.items.map((a) => a.id == id ? updated : a).toList();
      final nextUnread =
          wasUnread && state.unreadCount > 0 ? state.unreadCount - 1 : state.unreadCount;
      state = state.copyWith(items: nextItems, unreadCount: nextUnread);
    } on ApiException catch (e) {
      state = state.copyWith(errorMessage: e.localizedMessage(l10n));
    }
  }

  Future<void> loadAdminAnnouncements(AppLocalizations l10n) async {
    state = state.copyWith(isLoading: true, clearError: true);
    try {
      final page = await _repo.getAdminAnnouncements(includeExpired: true, pageSize: 50);
      state = state.copyWith(
        isLoading: false,
        items: page.items,
      );
    } on ApiException catch (e) {
      state = state.copyWith(
        isLoading: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<bool> createAnnouncement({
    required AppLocalizations l10n,
    required String title,
    required String body,
    required bool isPinned,
    DateTime? expiresAtUtc,
    String? imagePath,
    String? imageFileName,
  }) async {
    state = state.copyWith(isActionBusy: true, clearError: true);
    try {
      await _repo.createAnnouncement(
        title: title,
        body: body,
        isPinned: isPinned,
        expiresAtUtc: expiresAtUtc,
        imagePath: imagePath,
        imageFileName: imageFileName,
      );
      await loadAdminAnnouncements(l10n);
      state = state.copyWith(isActionBusy: false);
      return true;
    } on ApiException catch (e) {
      state = state.copyWith(
        isActionBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
      return false;
    }
  }

  Future<bool> updateAnnouncement({
    required AppLocalizations l10n,
    required String id,
    required String title,
    required String body,
    required bool isPinned,
    DateTime? expiresAtUtc,
    bool removeImage = false,
    String? imagePath,
    String? imageFileName,
  }) async {
    state = state.copyWith(isActionBusy: true, clearError: true);
    try {
      await _repo.updateAnnouncement(
        id: id,
        title: title,
        body: body,
        isPinned: isPinned,
        expiresAtUtc: expiresAtUtc,
        removeImage: removeImage,
        imagePath: imagePath,
        imageFileName: imageFileName,
      );
      await loadAdminAnnouncements(l10n);
      state = state.copyWith(isActionBusy: false);
      return true;
    } on ApiException catch (e) {
      state = state.copyWith(
        isActionBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
      return false;
    }
  }

  Future<bool> deleteAnnouncement(String id, AppLocalizations l10n) async {
    state = state.copyWith(isActionBusy: true, clearError: true);
    try {
      await _repo.deleteAnnouncement(id);
      final nextItems = state.items.where((a) => a.id != id).toList();
      state = state.copyWith(isActionBusy: false, items: nextItems);
      return true;
    } on ApiException catch (e) {
      state = state.copyWith(
        isActionBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
      return false;
    }
  }

  Future<Uint8List> loadImageBytes(String id) => _repo.downloadImageBytes(id);
}
