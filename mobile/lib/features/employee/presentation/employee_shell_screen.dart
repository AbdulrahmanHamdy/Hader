import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:hader_mobile/features/announcements/presentation/announcement_controller.dart';
import 'package:hader_mobile/features/auth/presentation/auth_controller.dart';
import 'package:hader_mobile/features/auth/presentation/widgets/app_controls_bar.dart';
import 'package:hader_mobile/features/employee/presentation/employee_controller.dart';
import 'package:hader_mobile/features/employee/presentation/tabs/employee_account_tab.dart';
import 'package:hader_mobile/features/employee/presentation/tabs/employee_history_tab.dart';
import 'package:hader_mobile/features/employee/presentation/tabs/employee_home_tab.dart';
import 'package:hader_mobile/features/leave/presentation/employee_leave_tab.dart';
import 'package:hader_mobile/features/notifications/presentation/notification_bell_button.dart';
import 'package:hader_mobile/features/notifications/presentation/notification_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class EmployeeShellScreen extends ConsumerStatefulWidget {
  const EmployeeShellScreen({super.key});

  @override
  ConsumerState<EmployeeShellScreen> createState() =>
      _EmployeeShellScreenState();
}

class _EmployeeShellScreenState extends ConsumerState<EmployeeShellScreen> {
  int _tabIndex = 0;
  bool _initialized = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (!_initialized) {
      _initialized = true;
      final l10n = AppLocalizations.of(context);
      Future.microtask(() {
        ref.read(employeeControllerProvider.notifier).refreshAll(l10n);
        ref
            .read(notificationControllerProvider.notifier)
            .syncAfterSignIn(l10n, isEmployee: true);
        ref
            .read(announcementControllerProvider.notifier)
            .refreshUnreadCount();
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final companyName = ref.watch(authControllerProvider).user?.companyName;
    final unreadAnnouncements = ref.watch(
      announcementControllerProvider.select((s) => s.unreadCount),
    );

    final pages = const [
      EmployeeHomeTab(),
      EmployeeHistoryTab(),
      EmployeeLeaveTab(),
      EmployeeAccountTab(),
    ];

    return Scaffold(
      appBar: AppBar(
        title: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(l10n.employeeHomeTitle),
            if (companyName != null && companyName.isNotEmpty)
              Text(
                companyName,
                style: Theme.of(context).textTheme.labelSmall?.copyWith(
                      color: Theme.of(context).colorScheme.primary,
                    ),
              ),
          ],
        ),
        actions: [
          IconButton(
            tooltip: l10n.announcementsTitle,
            onPressed: () => context.push('/employee/announcements'),
            icon: Badge.count(
              count: unreadAnnouncements,
              isLabelVisible: unreadAnnouncements > 0,
              child: const Icon(Icons.campaign_outlined),
            ),
          ),
          const NotificationBellButton(route: '/employee/notifications'),
          const AppControlsActions(),
        ],
      ),
      body: pages[_tabIndex],
      bottomNavigationBar: NavigationBar(
        selectedIndex: _tabIndex,
        onDestinationSelected: (idx) => setState(() => _tabIndex = idx),
        destinations: [
          NavigationDestination(
            icon: const Icon(Icons.fingerprint),
            label: l10n.navToday,
          ),
          NavigationDestination(
            icon: const Icon(Icons.history),
            label: l10n.navHistory,
          ),
          NavigationDestination(
            icon: const Icon(Icons.event_note_outlined),
            label: l10n.navLeaves,
          ),
          NavigationDestination(
            icon: const Icon(Icons.person_outline),
            label: l10n.navAccount,
          ),
        ],
      ),
    );
  }
}
