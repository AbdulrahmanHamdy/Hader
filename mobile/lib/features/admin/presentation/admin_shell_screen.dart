import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:hader_mobile/features/admin/presentation/admin_controller.dart';
import 'package:hader_mobile/features/admin/presentation/tabs/admin_attendance_tab.dart';
import 'package:hader_mobile/features/admin/presentation/tabs/admin_dashboard_tab.dart';
import 'package:hader_mobile/features/admin/presentation/tabs/admin_employees_tab.dart';
import 'package:hader_mobile/features/admin/presentation/tabs/admin_requests_tab.dart';
import 'package:hader_mobile/features/admin/presentation/tabs/admin_settings_tab.dart';
import 'package:hader_mobile/features/auth/presentation/auth_controller.dart';
import 'package:hader_mobile/features/auth/presentation/widgets/app_controls_bar.dart';
import 'package:hader_mobile/features/notifications/presentation/notification_bell_button.dart';
import 'package:hader_mobile/features/notifications/presentation/notification_controller.dart';
import 'package:hader_mobile/l10n/app_localizations.dart';

class AdminShellScreen extends ConsumerStatefulWidget {
  const AdminShellScreen({super.key});

  @override
  ConsumerState<AdminShellScreen> createState() => _AdminShellScreenState();
}

class _AdminShellScreenState extends ConsumerState<AdminShellScreen> {
  int _tabIndex = 0;
  bool _initialized = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (!_initialized) {
      _initialized = true;
      final l10n = AppLocalizations.of(context);
      Future.microtask(() {
        ref.read(adminControllerProvider.notifier).loadAll(l10n);
        ref
            .read(notificationControllerProvider.notifier)
            .syncAfterSignIn(l10n, isEmployee: false);
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final companyName = ref.watch(authControllerProvider).user?.companyName;

    const tabs = [
      AdminDashboardTab(),
      AdminEmployeesTab(),
      AdminAttendanceTab(),
      AdminRequestsTab(),
      AdminSettingsTab(),
    ];

    return Scaffold(
      appBar: AppBar(
        title: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(l10n.adminHomeTitle),
            if (companyName != null && companyName.isNotEmpty)
              Text(
                companyName,
                style: Theme.of(context).textTheme.labelSmall?.copyWith(
                      color: Theme.of(context).colorScheme.primary,
                    ),
              ),
          ],
        ),
        actions: const [
          NotificationBellButton(route: '/admin/notifications'),
          AppControlsActions(),
        ],
      ),
      body: tabs[_tabIndex],
      bottomNavigationBar: NavigationBar(
        selectedIndex: _tabIndex,
        onDestinationSelected: (idx) => setState(() => _tabIndex = idx),
        destinations: [
          NavigationDestination(
            icon: const Icon(Icons.dashboard_outlined),
            label: l10n.adminNavDashboard,
          ),
          NavigationDestination(
            icon: const Icon(Icons.people_outline),
            label: l10n.adminNavEmployees,
          ),
          NavigationDestination(
            icon: const Icon(Icons.fact_check_outlined),
            label: l10n.adminNavAttendance,
          ),
          NavigationDestination(
            icon: const Icon(Icons.approval_outlined),
            label: l10n.adminNavRequests,
          ),
          NavigationDestination(
            icon: const Icon(Icons.settings_outlined),
            label: l10n.adminNavSettings,
          ),
        ],
      ),
    );
  }
}
