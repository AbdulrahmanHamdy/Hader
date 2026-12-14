import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:hader_mobile/features/notifications/presentation/notification_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class NotificationBellButton extends ConsumerWidget {
  final String route;

  const NotificationBellButton({super.key, required this.route});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final unread = ref.watch(
      notificationControllerProvider.select((s) => s.unreadCount),
    );

    return IconButton(
      tooltip: l10n.notificationsTitle,
      onPressed: () => context.push(route),
      icon: Badge.count(
        count: unread,
        isLabelVisible: unread > 0,
        child: const Icon(Icons.notifications_outlined),
      ),
    );
  }
}
