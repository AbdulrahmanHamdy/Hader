import 'dart:async';
import 'dart:io';
import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/core/network/api_exception.dart';
import 'package:hader_mobile/core/security/secure_storage_service.dart';
import 'package:hader_mobile/core/settings/app_preferences_provider.dart';
import 'package:hader_mobile/features/auth/presentation/auth_controller.dart';
import 'package:hader_mobile/features/notifications/data/notification_models.dart';
import 'package:hader_mobile/features/notifications/data/notification_repository.dart';
import 'package:hader_mobile/features/notifications/services/firebase_push_service.dart';
import 'package:hader_mobile/features/notifications/services/local_reminder_service.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class NotificationState {
  final bool isLoading;
  final bool isActionBusy;
  final List<NotificationItem> items;
  final int unreadCount;
  final bool remindersEnabled;
  final String? errorMessage;
  final String? feedbackMessage;

  const NotificationState({
    this.isLoading = false,
    this.isActionBusy = false,
    this.items = const [],
    this.unreadCount = 0,
    this.remindersEnabled = true,
    this.errorMessage,
    this.feedbackMessage,
  });

  NotificationState copyWith({
    bool? isLoading,
    bool? isActionBusy,
    List<NotificationItem>? items,
    int? unreadCount,
    bool? remindersEnabled,
    String? errorMessage,
    bool clearError = false,
    String? feedbackMessage,
    bool clearFeedback = false,
  }) {
    return NotificationState(
      isLoading: isLoading ?? this.isLoading,
      isActionBusy: isActionBusy ?? this.isActionBusy,
      items: items ?? this.items,
      unreadCount: unreadCount ?? this.unreadCount,
      remindersEnabled: remindersEnabled ?? this.remindersEnabled,
      errorMessage: clearError ? null : (errorMessage ?? this.errorMessage),
      feedbackMessage:
          clearFeedback ? null : (feedbackMessage ?? this.feedbackMessage),
    );
  }
}

final notificationRepositoryProvider = Provider<NotificationRepository>(
  (ref) => NotificationRepository(ref.watch(dioClientProvider).dio),
);

final localReminderServiceProvider = Provider<LocalReminderService>(
  (ref) => LocalReminderService(),
);

final firebasePushServiceProvider = Provider<FirebasePushService>(
  (ref) => FirebasePushService(),
);

final notificationControllerProvider =
    StateNotifierProvider<NotificationController, NotificationState>((ref) {
  return NotificationController(
    ref.watch(notificationRepositoryProvider),
    ref.watch(secureStorageProvider),
    ref.watch(localReminderServiceProvider),
    ref.watch(firebasePushServiceProvider),
  );
});

class NotificationController extends StateNotifier<NotificationState> {
  final NotificationRepository _repo;
  final SecureStorageService _storage;
  final LocalReminderService _localReminders;
  final FirebasePushService _pushService;

  StreamSubscription<String>? _tokenSub;
  StreamSubscription<dynamic>? _messageSub;
  bool _listenersAttached = false;

  NotificationController(
    this._repo,
    this._storage,
    this._localReminders,
    this._pushService,
  ) : super(const NotificationState()) {
    _loadPrefs();
  }

  Future<void> _loadPrefs() async {
    try {
      final enabled = await _storage.readRemindersEnabled();
      if (mounted) {
        state = state.copyWith(remindersEnabled: enabled);
      }
    } catch (_) {}
  }

  Future<void> loadNotifications(
    AppLocalizations l10n, {
    bool? unreadOnly,
  }) async {
    state = state.copyWith(
      isLoading: true,
      clearError: true,
      clearFeedback: true,
    );
    try {
      final page = await _repo.getNotifications(unreadOnly: unreadOnly, pageSize: 50);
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
      final page = await _repo.getNotifications(pageSize: 1);
      if (mounted) {
        state = state.copyWith(unreadCount: page.unreadCount);
      }
    } catch (_) {}
  }

  Future<void> markRead(String id, AppLocalizations l10n) async {
    try {
      final updated = await _repo.markRead(id);
      final wasUnread = state.items.any((n) => n.id == id && !n.isRead);
      final nextItems = state.items
          .map((n) => n.id == id ? updated : n)
          .toList();
      final nextUnread =
          wasUnread && state.unreadCount > 0 ? state.unreadCount - 1 : state.unreadCount;
      state = state.copyWith(items: nextItems, unreadCount: nextUnread);
    } on ApiException catch (e) {
      state = state.copyWith(errorMessage: e.localizedMessage(l10n));
    }
  }

  Future<void> markAllRead(AppLocalizations l10n) async {
    state = state.copyWith(isActionBusy: true, clearError: true);
    try {
      await _repo.markAllRead();
      final now = DateTime.now().toUtc();
      final nextItems = state.items
          .map((n) => n.isRead ? n : n.copyWith(isRead: true, readAtUtc: now))
          .toList();
      state = state.copyWith(
        isActionBusy: false,
        items: nextItems,
        unreadCount: 0,
      );
    } on ApiException catch (e) {
      state = state.copyWith(
        isActionBusy: false,
        errorMessage: e.localizedMessage(l10n),
      );
    }
  }

  Future<void> syncAfterSignIn(
    AppLocalizations l10n, {
    required bool isEmployee,
  }) async {
    await refreshUnreadCount();
    await _syncPushTokenInternal(requestPermission: true);
    if (isEmployee) {
      await syncReminders(l10n, showFeedback: false);
    }
  }

  Future<void> syncReminders(
    AppLocalizations l10n, {
    bool showFeedback = false,
  }) async {
    try {
      final enabled = await _storage.readRemindersEnabled();
      state = state.copyWith(remindersEnabled: enabled);
      if (!enabled) {
        await _localReminders.cancelAll();
        return;
      }

      await _localReminders.requestPermissions();
      final schedule = await _repo.getReminderSchedule();
      await _localReminders.syncReminders(
        schedule: schedule,
        enabled: true,
        checkInTitle: l10n.reminderCheckInTitle,
        checkInBody: l10n.reminderCheckInBody,
        checkOutTitle: l10n.reminderCheckOutTitle,
        checkOutBody: l10n.reminderCheckOutBody,
      );
      if (showFeedback) {
        state = state.copyWith(feedbackMessage: l10n.remindersSyncedMessage);
      }
    } on ApiException catch (e) {
      if (showFeedback) {
        state = state.copyWith(errorMessage: e.localizedMessage(l10n));
      }
    } catch (_) {}
  }

  Future<void> setRemindersEnabled(
    bool enabled,
    AppLocalizations l10n,
  ) async {
    state = state.copyWith(
      remindersEnabled: enabled,
      clearError: true,
      clearFeedback: true,
    );
    await _storage.saveRemindersEnabled(enabled);
    if (enabled) {
      await syncReminders(l10n, showFeedback: true);
    } else {
      await _localReminders.cancelAll();
    }
  }

  Future<void> onSignedOut() async {
    try {
      await _localReminders.cancelAll();
    } catch (_) {}
    state = const NotificationState();
  }

  Future<void> _syncPushTokenInternal({bool requestPermission = false}) async {
    try {
      final token =
          await _pushService.getFcmToken(requestPermission: requestPermission);
      if (token != null && token.isNotEmpty) {
        await _repo.registerPushToken(
          token: token,
          platform: !kIsWeb && Platform.isIOS ? 'iOS' : 'Android',
        );
      }

      if (!_listenersAttached) {
        _listenersAttached = true;
        _tokenSub = _pushService.onTokenRefresh.listen((newToken) async {
          if (newToken.isEmpty) return;
          try {
            await _repo.registerPushToken(
              token: newToken,
              platform: !kIsWeb && Platform.isIOS ? 'iOS' : 'Android',
            );
          } catch (_) {}
        });
        _messageSub = _pushService.onMessage.listen((_) {
          refreshUnreadCount();
        });
      }
    } catch (_) {}
  }

  @override
  void dispose() {
    _tokenSub?.cancel();
    _messageSub?.cancel();
    super.dispose();
  }
}
