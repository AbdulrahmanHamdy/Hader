import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/features/notifications/data/notification_models.dart';
import 'package:hader_mobile/features/notifications/presentation/notification_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';
import 'package:intl/intl.dart';

class NotificationsScreen extends ConsumerStatefulWidget {
  const NotificationsScreen({super.key});

  @override
  ConsumerState<NotificationsScreen> createState() =>
      _NotificationsScreenState();
}

class _NotificationsScreenState extends ConsumerState<NotificationsScreen> {
  bool _initialized = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (!_initialized) {
      _initialized = true;
      final l10n = AppLocalizations.of(context);
      Future.microtask(
        () => ref
            .read(notificationControllerProvider.notifier)
            .loadNotifications(l10n),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(notificationControllerProvider);
    final notifier = ref.read(notificationControllerProvider.notifier);
    final theme = Theme.of(context);
    final fmt = DateFormat('yyyy-MM-dd HH:mm');

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.notificationsTitle),
        actions: [
          if (state.unreadCount > 0)
            TextButton.icon(
              onPressed:
                  state.isActionBusy ? null : () => notifier.markAllRead(l10n),
              icon: const Icon(Icons.done_all),
              label: Text(l10n.markAllReadButton),
            ),
        ],
      ),
      body: Builder(
        builder: (context) {
          if (state.isLoading && state.items.isEmpty) {
            return const Center(child: CircularProgressIndicator());
          }

          if (state.errorMessage != null && state.items.isEmpty) {
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(
                      Icons.error_outline,
                      size: 48,
                      color: theme.colorScheme.error,
                    ),
                    const SizedBox(height: 12),
                    Text(
                      state.errorMessage!,
                      textAlign: TextAlign.center,
                      style: TextStyle(color: theme.colorScheme.error),
                    ),
                    const SizedBox(height: 12),
                    FilledButton.icon(
                      onPressed: () => notifier.loadNotifications(l10n),
                      icon: const Icon(Icons.refresh),
                      label: Text(l10n.retryCheck),
                    ),
                  ],
                ),
              ),
            );
          }

          if (state.items.isEmpty) {
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(
                      Icons.notifications_none_outlined,
                      size: 56,
                      color: theme.colorScheme.outline,
                    ),
                    const SizedBox(height: 12),
                    Text(
                      l10n.noNotificationsFound,
                      textAlign: TextAlign.center,
                      style: theme.textTheme.titleMedium,
                    ),
                  ],
                ),
              ),
            );
          }

          return RefreshIndicator(
            onRefresh: () => notifier.loadNotifications(l10n),
            child: ListView.separated(
              padding: const EdgeInsets.all(16),
              itemCount: state.items.length,
              separatorBuilder: (_, _) => const SizedBox(height: 8),
              itemBuilder: (context, index) {
                final item = state.items[index];
                final icon = _iconForType(item.type);
                return Card(
                  color: item.isRead
                      ? null
                      : theme.colorScheme.primaryContainer.withValues(alpha: 0.28),
                  child: ListTile(
                    leading: CircleAvatar(
                      backgroundColor: item.isRead
                          ? theme.colorScheme.surfaceContainerHighest
                          : theme.colorScheme.primaryContainer,
                      child: Icon(
                        icon,
                        color: item.isRead
                            ? theme.colorScheme.onSurfaceVariant
                            : theme.colorScheme.primary,
                      ),
                    ),
                    title: Text(
                      item.title,
                      style: TextStyle(
                        fontWeight:
                            item.isRead ? FontWeight.normal : FontWeight.bold,
                      ),
                    ),
                    subtitle: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const SizedBox(height: 4),
                        Text(item.body),
                        const SizedBox(height: 4),
                        Text(
                          fmt.format(item.createdAtUtc.toLocal()),
                          style: theme.textTheme.bodySmall?.copyWith(
                            color: theme.colorScheme.outline,
                          ),
                        ),
                      ],
                    ),
                    trailing: item.isRead
                        ? null
                        : Icon(
                            Icons.circle,
                            size: 10,
                            color: theme.colorScheme.primary,
                          ),
                    onTap: item.isRead
                        ? null
                        : () => notifier.markRead(item.id, l10n),
                  ),
                );
              },
            ),
          );
        },
      ),
    );
  }

  IconData _iconForType(AppNotificationType type) {
    return switch (type) {
      AppNotificationType.leaveSubmitted ||
      AppNotificationType.leaveReviewed =>
        Icons.event_note_outlined,
      AppNotificationType.correctionSubmitted ||
      AppNotificationType.correctionReviewed =>
        Icons.edit_calendar_outlined,
      AppNotificationType.announcementPublished => Icons.campaign_outlined,
    };
  }
}
